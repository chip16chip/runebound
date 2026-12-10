from __future__ import annotations

import asyncio
from collections import deque
from contextlib import asynccontextmanager
from dataclasses import dataclass, field
import json
import logging
import math
import os
import re
import time
from typing import Annotated, Literal
from uuid import UUID

from fastapi import FastAPI, HTTPException, Response, WebSocket, WebSocketDisconnect
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, ConfigDict, Field, StrictBool, TypeAdapter, ValidationError, field_validator, model_validator

from .database import Database, DuplicateConflict

logger = logging.getLogger("runebound")
ROOM = re.compile(r"^[A-Z0-9][A-Z0-9_-]{0,11}$")
Unit = Annotated[float,Field(ge=0,le=1,strict=True,allow_inf_nan=False)]
Nonnegative = Annotated[float,Field(ge=0,strict=True,allow_inf_nan=False)]
StrictInt = Annotated[int,Field(strict=True)]


class Message(BaseModel):
    model_config = ConfigDict(extra="forbid",allow_inf_nan=False)


# Mirrors GameRules (Day 2 duel balance, 08/12/2026): summon cost per tier, and bigger monsters must be
# summoned further from the gate (max y = 0.45 - 0.025 * tier). Used by offline duel and multiplayer alike.
SUMMON_COST = {0:2,2:3,3:4,6:6,9:10}
MAX_SUMMON_Y = 0.45
SUMMON_DEPTH_PER_TIER = 0.025


def max_summon_y(tier):
    return MAX_SUMMON_Y-SUMMON_DEPTH_PER_TIER*tier


class Spawn(Message):
    t: Literal["spawn"]
    type: Literal[0,2,3,6,9]
    x: Unit
    y: Annotated[float,Field(ge=0,le=0.45,strict=True)]

    @field_validator("type",mode="before")
    @classmethod
    def strict_tier(cls,value):
        if type(value) is not int:
            raise ValueError("Tier must be an integer")
        return value

    @model_validator(mode="after")
    def summon_depth(self):
        if self.y>max_summon_y(self.type)+1e-6:
            raise ValueError("Bigger monsters must be summoned further from the gate")
        return self


Monster = tuple[Annotated[int,Field(ge=1,strict=True)],Annotated[int,Field(ge=0,le=9,strict=True)],Unit,Unit,
                Nonnegative,Annotated[float,Field(gt=0,strict=True)],Annotated[float,Field(ge=0,le=10,strict=True)]]


class State(Message):
    t: Literal["state"]
    hp: Annotated[float,Field(ge=0,le=100,strict=True)]
    score: Annotated[int,Field(ge=0,le=10000000,strict=True)]
    left: Annotated[float,Field(ge=0,le=120,strict=True)]
    m: Annotated[list[Monster],Field(max_length=256)]

    @model_validator(mode="after")
    def valid_monsters(self):
        if len({monster[0] for monster in self.m}) != len(self.m) or any(monster[4]>monster[5] for monster in self.m):
            raise ValueError("Invalid monster identifiers or hp")
        return self


Point = tuple[Annotated[float,Field(ge=-0.5,le=0.5,strict=True)],Annotated[float,Field(ge=-0.5,le=0.5,strict=True)]]


class Shot(Message):
    t: Literal["shot"]
    shape: Annotated[list[Annotated[list[Point],Field(min_length=2,max_length=512)]],Field(min_length=1,max_length=8)]
    color: Annotated[str,Field(pattern=r"^#[0-9a-fA-F]{6}$")]
    x: Unit
    y: Unit

    @model_validator(mode="after")
    def point_budget(self):
        if sum(map(len,self.shape))>2048:
            raise ValueError("Too many shape points")
        return self


class End(Message):
    t: Literal["end"]
    win: StrictBool


Protocol = TypeAdapter(Annotated[Spawn|State|Shot|End,Field(discriminator="t")])


class RunCreate(Message):
    id: UUID
    room: Annotated[str | None,Field(max_length=12)] = None
    mode: Literal["offline","multiplayer"]
    winner: Literal["def","att"]
    score: Annotated[int,Field(ge=0,le=10000000,strict=True)]
    wave: Annotated[int,Field(ge=0,le=10,strict=True)]
    gate_hp: Annotated[int,Field(ge=0,le=100,strict=True)]
    duration_s: Annotated[float,Field(ge=0,le=3600,strict=True)]

    @model_validator(mode="after")
    def room_for_mode(self):
        if self.room is not None and not ROOM.fullmatch(self.room):
            raise ValueError("Invalid room")
        if self.mode=="multiplayer" and self.room is None:
            raise ValueError("Multiplayer requires room")
        return self


@dataclass
class Room:
    players: dict[str,WebSocket] = field(default_factory=dict)
    started: bool = False
    ended: bool = False
    energy: float = 10.0
    energy_at: float = 0.0


class RoomManager:
    def __init__(self,maximum=64,clock=time.monotonic):
        self.rooms: dict[str,Room] = {}
        self.lock = asyncio.Lock()
        self.maximum = maximum
        self.clock = clock

    async def join(self,code,role,socket):
        async with self.lock:
            room=self.rooms.get(code)
            if room is None:
                if len(self.rooms)>=self.maximum: return None,[]
                room=self.rooms[code]=Room()
            if role in room.players or room.ended: return None,[]
            room.players[role]=socket
            peers=[]
            if len(room.players)==2:
                room.started=True
                room.energy=10
                room.energy_at=self.clock()
                peers=list(room.players.values())
            return room,peers

    async def leave(self,code,role,socket):
        async with self.lock:
            room=self.rooms.get(code)
            if room is None or room.players.get(role) is not socket: return None
            room.players.pop(role)
            if room.started: room.ended=True
            other=next(iter(room.players.values()),None)
            if not room.players: self.rooms.pop(code,None)
            return other

    def accept_message(self,room,role,message):
        if not room.started: raise ValueError("Room not ready")
        if room.ended: return False
        if role=="att" and not isinstance(message,Spawn): raise ValueError("Wrong sender role")
        if role=="def" and isinstance(message,Spawn): raise ValueError("Wrong sender role")
        if isinstance(message,Spawn):
            now=self.clock()
            room.energy=min(10,room.energy+max(0,now-room.energy_at)*1.1)
            room.energy_at=now
            cost=SUMMON_COST[message.type]
            # Day 3: the attacker's own energy meter runs on its clock and messages arrive with network jitter, so a
            # summon sent right at the threshold can reach the server a little early. Drop that summon (it is not
            # relayed, energy is untouched) instead of closing the socket and killing the match for both players.
            if room.energy+1e-8<cost:
                logger.info("Spawn dropped: insufficient energy (%.2f < %d)",room.energy,cost)
                return False
            room.energy-=cost
        if isinstance(message,End): room.ended=True
        return True


async def send_safely(socket,payload):
    try:
        await asyncio.wait_for(socket.send_json(payload),timeout=3)
        return True
    except Exception:
        return False


async def close_safely(socket,code=1000):
    try:
        await asyncio.wait_for(socket.close(code=code),timeout=3)
    except Exception:
        pass


def create_app(database=None,manager=None,receive_timeout=150):
    if receive_timeout<=0:
        raise ValueError("WebSocket receive timeout must be positive")
    database=database if database is not None else Database.from_environment()
    manager=manager if manager is not None else RoomManager(maximum=max(1,min(1024,int(os.getenv("RUNEB_MAX_ROOMS","64")))))

    @asynccontextmanager
    async def lifespan(app):
        yield
        await asyncio.gather(*(close_safely(socket,1001)
                               for room in list(manager.rooms.values())
                               for socket in list(room.players.values())))

    app=FastAPI(title="Runebound room and match service",lifespan=lifespan)
    app.state.database=database
    app.state.room_manager=manager
    origins=[value.strip() for value in os.getenv("RUNEB_CORS_ORIGINS","").split(",") if value.strip()]
    if origins:
        if "*" in origins: raise ValueError("Wildcard CORS is not permitted")
        app.add_middleware(CORSMiddleware,allow_origins=origins,allow_methods=["GET","POST"],allow_headers=["Content-Type"])

    @app.get("/health")
    def health():
        return {"ok":True,"rooms":len(manager.rooms),"database_configured":database.engine is not None}

    @app.post("/api/runs")
    def save_run(run:RunCreate,response:Response):
        try:
            record,created=database.save(run)
        except DuplicateConflict:
            raise HTTPException(409,"ID trận đã tồn tại với nội dung khác") from None
        except Exception as error:
            logger.warning("Match database unavailable (%s)",type(error).__name__)
            raise HTTPException(503,"Chưa lưu được trận: database chưa sẵn sàng. Có thể thử lại cùng ID.") from None
        response.status_code=201 if created else 200
        return {"ok":True,"created":created,"match":record}

    @app.get("/api/runs")
    def latest_runs():
        try: return {"runs":database.latest()}
        except Exception as error:
            logger.warning("Match database unavailable (%s)",type(error).__name__)
            raise HTTPException(503,"Chưa đọc được kết quả: database chưa sẵn sàng.") from None

    @app.websocket("/ws/{room_code}")
    async def websocket_room(socket:WebSocket,room_code:str,role:str=""):
        try:
            await asyncio.wait_for(socket.accept(),timeout=3)
        except asyncio.TimeoutError:
            return
        if not ROOM.fullmatch(room_code) or role not in {"def","att"}:
            await send_safely(socket,{"t":"full"})
            await close_safely(socket,1008)
            return
        room,ready=await manager.join(room_code,role,socket)
        if room is None:
            await send_safely(socket,{"t":"full"})
            await close_safely(socket,1008)
            return
        other="att" if role=="def" else "def"
        stamps=deque()
        try:
            for peer in ready: await send_safely(peer,{"t":"ready"})
            while True:
                # A legitimate attacker can stay idle for the full 120-second
                # match. The extra 30 seconds allow end/disconnect delivery.
                text=await asyncio.wait_for(socket.receive_text(),timeout=receive_timeout)
                if len(text.encode("utf-8"))>65536: raise ValueError("Message too large")
                now=manager.clock()
                while stamps and now-stamps[0]>=1: stamps.popleft()
                if len(stamps)>=60: raise ValueError("Message rate limit")
                stamps.append(now)
                message=Protocol.validate_json(text)
                if not manager.accept_message(room,role,message): continue
                peer=room.players.get(other)
                if peer is not None: await send_safely(peer,message.model_dump(mode="json"))
        except WebSocketDisconnect:
            pass
        except asyncio.TimeoutError:
            await close_safely(socket,1001)
        except (ValueError,ValidationError,TypeError,KeyError):
            await close_safely(socket,1008)
        finally:
            peer=await manager.leave(room_code,role,socket)
            if peer is not None: await send_safely(peer,{"t":"left"})
    return app


app=create_app()
