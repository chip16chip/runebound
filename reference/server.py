import json, time
from pathlib import Path
from fastapi import FastAPI, WebSocket, WebSocketDisconnect, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse

BASE = Path(__file__).parent
DATA = BASE / "data"
DATA.mkdir(exist_ok=True)
app = FastAPI()
app.add_middleware(CORSMiddleware, allow_origins=["*"], allow_methods=["*"], allow_headers=["*"])
rooms: dict[str, dict[str, WebSocket]] = {}


@app.get("/")
def index():
    return FileResponse(BASE / "static" / "index.html")


@app.post("/api/runs")
async def save_run(request: Request):
    run = await request.json()
    run["received_at"] = time.time()
    with open(DATA / "runs.jsonl", "a", encoding="utf-8") as f:
        f.write(json.dumps(run, ensure_ascii=False) + "\n")
    return {"ok": True}


@app.websocket("/ws/{room}")
async def ws_room(ws: WebSocket, room: str, role: str):
    await ws.accept()
    players = rooms.setdefault(room, {})
    if role not in ("def", "att") or role in players:
        await ws.send_json({"t": "full"})
        await ws.close()
        return
    players[role] = ws
    other = "att" if role == "def" else "def"
    print(f"[room {room}] {role} joined", flush=True)
    try:
        if other in players:
            for p in list(players.values()):
                await p.send_json({"t": "ready"})
        while True:
            msg = await ws.receive_text()
            if other in players:
                try:
                    await players[other].send_text(msg)
                except Exception:
                    pass
    except WebSocketDisconnect:
        pass
    finally:
        players.pop(role, None)
        print(f"[room {room}] {role} left", flush=True)
        if other in players:
            try:
                await players[other].send_json({"t": "left"})
            except Exception:
                pass
        if not players:
            rooms.pop(room, None)
