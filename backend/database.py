from __future__ import annotations

import datetime as dt
import os
import ssl
import threading
from uuid import UUID

from sqlalchemy import DateTime, Double, Integer, String, create_engine, select
from sqlalchemy.engine import URL
from sqlalchemy.orm import DeclarativeBase, Mapped, Session, mapped_column


class Base(DeclarativeBase):
    pass


class Match(Base):
    __tablename__ = "matches"
    id: Mapped[str] = mapped_column(String(36), primary_key=True)
    room: Mapped[str | None] = mapped_column(String(12), nullable=True)
    mode: Mapped[str] = mapped_column(String(16))
    winner: Mapped[str] = mapped_column(String(3))
    score: Mapped[int] = mapped_column(Integer)
    wave: Mapped[int] = mapped_column(Integer)
    gate_hp: Mapped[int] = mapped_column(Integer)
    duration_s: Mapped[float] = mapped_column(Double)
    created_at: Mapped[dt.datetime] = mapped_column(DateTime, default=lambda: dt.datetime.now(dt.timezone.utc).replace(tzinfo=None), index=True)


class DuplicateConflict(Exception):
    pass


class Database:
    def __init__(self, engine=None):
        self.engine = engine
        self.initialized = False
        self.schema_lock = threading.Lock()

    @classmethod
    def from_environment(cls):
        host = os.getenv("MYSQL_HOST", "")
        if not host:
            return cls()
        # TLS verification remains enabled for local Docker and cloud alike.
        context = ssl.create_default_context(cafile=os.getenv("MYSQL_SSL_CA") or None)
        context.check_hostname = True
        context.verify_mode = ssl.CERT_REQUIRED
        url = URL.create("mysql+pymysql", username=os.environ["MYSQL_USER"],
                         password=os.environ["MYSQL_PASSWORD"], host=host,
                         port=int(os.getenv("MYSQL_PORT", "3306")), database=os.environ["MYSQL_DATABASE"],
                         query={"charset":"utf8mb4"})
        return cls(create_engine(url, connect_args={"ssl":context,"connect_timeout":5,"read_timeout":5,"write_timeout":5},
                                 pool_pre_ping=True,pool_recycle=1800,pool_size=3,max_overflow=3))

    def ensure_schema(self):
        if self.engine is None:
            raise RuntimeError("Database is not configured")
        if not self.initialized:
            with self.schema_lock:
                if not self.initialized:
                    # Creates missing tables only; never drops or alters existing tables.
                    Base.metadata.create_all(self.engine)
                    self.initialized = True

    @staticmethod
    def row(match):
        return {name:getattr(match,name) for name in ("id","room","mode","winner","score","wave","gate_hp","duration_s","created_at")}

    def save(self, payload):
        self.ensure_schema()
        values = payload.model_dump()
        values["id"] = str(values["id"])
        with Session(self.engine) as session:
            existing = session.get(Match,values["id"])
            if existing is not None:
                if any(getattr(existing,key) != value for key,value in values.items()):
                    raise DuplicateConflict()
                return self.row(existing),False
            match = Match(**values)
            session.add(match)
            try:
                session.commit()
            except Exception:
                session.rollback()
                existing = session.get(Match,values["id"])
                if existing is not None:
                    if any(getattr(existing,key) != value for key,value in values.items()):
                        raise DuplicateConflict() from None
                    return self.row(existing),False
                raise
            session.refresh(match)
            return self.row(match),True

    def latest(self):
        self.ensure_schema()
        with Session(self.engine) as session:
            return [self.row(match) for match in session.scalars(select(Match).order_by(Match.created_at.desc(),Match.id.desc()).limit(20))]
