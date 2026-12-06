"""Verify real API + MySQL local writes without reading credential files.

Creates one explicitly identified integration-test record and leaves it intact.
No cloud requests or SQL deletion. Docker exec receives only a non-secret UUID.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import http.client
from pathlib import Path
import subprocess
import time
import urllib.error
import urllib.request
import uuid


ROOT=Path(__file__).resolve().parents[1]


def request(method,path,payload=None):
    body=json.dumps(payload).encode() if payload is not None else None
    query=urllib.request.Request("http://127.0.0.1:8000"+path,data=body,method=method,
                                 headers={"Content-Type":"application/json"})
    with urllib.request.urlopen(query,timeout=10) as response:
        return response.status,json.load(response)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--docker",required=True)
    options=parser.parse_args()
    deadline=time.monotonic()+20
    while True:
        try:
            status,health=request("GET","/health")
            break
        except (urllib.error.URLError,ConnectionError,http.client.RemoteDisconnected,TimeoutError):
            if time.monotonic()>=deadline:
                raise RuntimeError("Backend did not become ready within 20 seconds") from None
            time.sleep(0.25)
    assert status==200 and health["ok"] and health["database_configured"]
    identity=str(uuid.uuid4())
    payload={"id":identity,"room":None,"mode":"offline","winner":"def",
             "score":123,"wave":1,"gate_hp":100,"duration_s":0.1}
    first_status,first=request("POST","/api/runs",payload)
    repeat_status,repeat=request("POST","/api/runs",payload)
    _,latest=request("GET","/api/runs")
    assert first_status==201 and first["created"] is True
    assert repeat_status==200 and repeat["created"] is False
    assert sum(row["id"]==identity for row in latest["runs"])==1
    code='''
import json,ssl
from sqlalchemy import text
from backend.main import app
try:
    with app.state.database.engine.connect() as connection:
        socket=connection.connection.driver_connection._sock
        assert isinstance(socket,ssl.SSLSocket)
        assert socket.context.check_hostname and socket.context.verify_mode==ssl.CERT_REQUIRED
        result=connection.execute(text("SELECT id, mode, score, wave, gate_hp, duration_s FROM matches WHERE id=:id"),{"id":RECORD_ID}).mappings().one()
        count=connection.execute(text("SELECT COUNT(*) FROM matches WHERE id=:id"),{"id":RECORD_ID}).scalar_one()
        version=connection.exec_driver_sql("SELECT VERSION()").scalar_one()
        print(json.dumps({"row":dict(result),"count":count,"mysql_version":version,"tls_version":socket.version(),"tls_cipher":socket.cipher()[0],"certificate_verified":True,"hostname_verified":True}))
except Exception as error:
    print(json.dumps({"database_probe_error_type":type(error).__name__}))
    raise SystemExit(1)
'''.replace("RECORD_ID",repr(identity))
    result=subprocess.run([options.docker,"compose","--env-file",".env.docker.local","-p","runebound-day1",
                           "exec","-T","backend","python","-c",code],cwd=ROOT,capture_output=True,text=True,timeout=25)
    if result.returncode!=0:
        raise RuntimeError("Container SQL/TLS probe failed; credentials were not printed")
    database=json.loads(result.stdout)
    assert database["count"]==1 and database["row"]["id"]==identity
    assert database["row"]["score"]==123 and database["row"]["gate_hp"]==100
    report={"scope":"Real local integration-test record; not an actual game or cloud result",
            "record_id":identity,"post_status":first_status,"repeat_post_status":repeat_status,
            "latest_api_contains_record":True,"database":database,"result":"PASS"}
    path=ROOT/"evidence/local"/("mysql-local-probe-"+dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")+".json")
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open("x",encoding="utf-8") as output:
        json.dump(report,output,indent=2)
        output.write("\n")
    print(json.dumps({**report,"evidence_file":path.relative_to(ROOT).as_posix()},indent=2))


if __name__=="__main__":
    main()
