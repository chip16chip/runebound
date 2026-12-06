"""M0 MySQL probe/configuration. No game tables or Cloud acceptance are implied."""

from __future__ import annotations

import argparse
import datetime as dt
import getpass
import json
import secrets
import socket
import sys
import uuid
import warnings
from pathlib import Path

import pymysql
from dotenv import dotenv_values

ROOT = Path(__file__).resolve().parents[1]
ENV_FILE = ROOT / ".env.mysql.local"
DATABASE = "runebound_dev"


def save_report(name: str, report: dict) -> None:
    report["checked_at_utc"] = dt.datetime.now(dt.timezone.utc).isoformat()
    report["scope"] = "M0 local MySQL environment only; no game/Cloud acceptance"
    output = ROOT / "evidence" / "local" / name
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))


def probe(host: str, port: int) -> None:
    # The initial greeting is sent before authentication. No password is tried.
    with socket.create_connection((host, port), timeout=5) as connection:
        connection.settimeout(5)
        header = bytearray()
        while len(header) < 4:
            part = connection.recv(4 - len(header))
            if not part:
                raise RuntimeError("Incomplete MySQL greeting header")
            header.extend(part)
        size = int.from_bytes(header[:3], "little")
        if size < 2 or size > 1024 * 1024:
            raise RuntimeError("Unexpected MySQL greeting size")
        packet = bytearray()
        while len(packet) < size:
            part = connection.recv(size - len(packet))
            if not part:
                raise RuntimeError("Incomplete MySQL greeting")
            packet.extend(part)
        if packet[0] != 10 or b"\x00" not in packet[1:]:
            raise RuntimeError("The service did not return a MySQL protocol-10 greeting")
        server_version = bytes(packet[1:]).split(b"\x00", 1)[0].decode("ascii", "replace")
    save_report("mysql-probe-latest.json", {
        "host": host, "port": port, "protocol": 10,
        "server_version": server_version, "greeting": "PASS",
        "authentication": "NOT_TESTED", "write_read": "NOT_TESTED",
    })


def read_settings() -> dict:
    settings = dotenv_values(ENV_FILE)
    if not ENV_FILE.exists() or not settings.get("MYSQL_USER") or not settings.get("MYSQL_PASSWORD"):
        raise RuntimeError("MySQL credentials are not configured. Run the configure command in your own terminal.")
    host = settings.get("MYSQL_HOST", "127.0.0.1")
    if host not in ("127.0.0.1", "localhost", "::1"):
        raise RuntimeError("This M0 tool only connects to a local server")
    return {
        "host": host, "port": int(settings.get("MYSQL_PORT", "3306")),
        "user": settings["MYSQL_USER"], "password": settings["MYSQL_PASSWORD"],
        "database": settings.get("MYSQL_DATABASE", DATABASE),
        "charset": "utf8mb4", "connect_timeout": 5,
        "read_timeout": 10, "write_timeout": 10, "autocommit": False,
    }


def verify() -> None:
    settings = read_settings()
    marker = str(uuid.uuid4())
    with pymysql.connect(**settings) as connection:
        try:
            with connection.cursor() as cursor:
                cursor.execute("SELECT VERSION()")
                server_version = cursor.fetchone()[0]
                cursor.execute("CREATE TEMPORARY TABLE m0_environment_check (id CHAR(36) PRIMARY KEY, value VARCHAR(32)) ENGINE=InnoDB")
                cursor.execute("INSERT INTO m0_environment_check VALUES (%s, %s)", (marker, "environment-ok"))
                cursor.execute("SELECT value FROM m0_environment_check WHERE id = %s", (marker,))
                if cursor.fetchone() != ("environment-ok",):
                    raise RuntimeError("MySQL insert/read verification failed")
        finally:
            connection.rollback()
    save_report("mysql-latest.json", {
        "host": settings["host"], "port": settings["port"],
        "database": settings["database"], "server_version": server_version,
        "authentication": "PASS", "insert_read_rollback": "PASS",
        "permanent_game_tables_created": False,
    })


def configure(host: str, port: int) -> None:
    if ENV_FILE.exists():
        existing = dotenv_values(ENV_FILE)
        if existing.get("MYSQL_USER") and existing.get("MYSQL_PASSWORD"):
            print("Existing local configuration found; verifying without changing its account.")
            verify()
            return
        raise RuntimeError("An incomplete .env.mysql.local already exists. Fill it locally and run verify; it will not be overwritten.")
    if host not in ("127.0.0.1", "localhost", "::1"):
        raise RuntimeError("This M0 tool only configures a local server")
    if not sys.stdin.isatty():
        raise RuntimeError("Run configure in your own interactive terminal so the password can be entered securely.")
    print("Creates runebound_dev if missing and a new local-only account scoped to that database.")
    print("Existing databases/users/passwords are not reset. Admin credentials are never saved.")
    admin_user = input("MySQL admin username [root]: ").strip() or "root"
    with warnings.catch_warnings():
        warnings.simplefilter("error", getpass.GetPassWarning)
        admin_password = getpass.getpass("MySQL admin password (hidden): ")
    app_user = "rb_dev_" + secrets.token_hex(4)
    app_password = secrets.token_urlsafe(32)
    with pymysql.connect(
        host=host, port=port, user=admin_user, password=admin_password,
        charset="utf8mb4", connect_timeout=5, read_timeout=10, write_timeout=10,
        autocommit=True,
    ) as connection:
        with connection.cursor() as cursor:
            cursor.execute("CREATE DATABASE IF NOT EXISTS `runebound_dev` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci")
            cursor.execute("CREATE USER %s@%s IDENTIFIED BY %s", (app_user, "localhost", app_password))
            cursor.execute("GRANT ALL PRIVILEGES ON `runebound_dev`.* TO %s@%s", (app_user, "localhost"))
    # Exclusive creation also protects against a concurrent run overwriting secrets.
    with ENV_FILE.open("x", encoding="utf-8", newline="\n") as output:
        output.write(
            f"MYSQL_HOST={host}\nMYSQL_PORT={port}\nMYSQL_USER={app_user}\n"
            f"MYSQL_PASSWORD={app_password}\nMYSQL_DATABASE={DATABASE}\n"
        )
    print("Local app credentials saved to the Git-ignored .env.mysql.local; password is not displayed.")
    verify()


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("probe", "configure", "verify"))
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", default=3306, type=int)
    options = parser.parse_args()
    try:
        if options.host not in ("127.0.0.1", "localhost", "::1"):
            raise RuntimeError("This M0 tool only connects to a local server")
        if options.command == "probe":
            probe(options.host, options.port)
        elif options.command == "configure":
            configure(options.host, options.port)
        else:
            verify()
        return 0
    except pymysql.MySQLError as error:
        # Raw SQL error messages can include query text; never print them with secrets.
        code = error.args[0] if error.args else "unknown"
        print(f"MySQL error code: {code}. See docs/07_MYSQL_SETUP.md; no password was logged.", file=sys.stderr)
    except (RuntimeError, getpass.GetPassWarning) as error:
        print(str(error), file=sys.stderr)
    except (OSError, ValueError):
        print("Local file, network or configuration error. Check the setup guide; credentials were not printed.", file=sys.stderr)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
