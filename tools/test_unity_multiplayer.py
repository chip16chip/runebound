"""Run two real Unity Windows players against the existing loopback backend.

No mock sockets, credential reads, installs, firewall, LAN binding or cloud.
Only child processes started by this script are stopped. Evidence is exclusive.
Headless player tests verify transport + scene replication, not human UI/device AR.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import os
from pathlib import Path
import socket
import subprocess
import time
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]


def health():
    with urllib.request.urlopen("http://127.0.0.1:8000/health", timeout=5) as response:
        return json.load(response)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--player", type=Path, required=True)
    options = parser.parse_args()
    player = options.player.resolve()
    if not player.is_file() or not player.is_relative_to(ROOT):
        raise ValueError("Expected an existing player inside the workspace")
    before = health()
    if not before["ok"] or before["rooms"] != 0:
        raise RuntimeError("Backend must be healthy with zero rooms; no server state will be reset")
    run = ROOT / "evidence/local" / ("unity-multiplayer-" + dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ"))
    run.mkdir(parents=True, exist_ok=False)
    children = []
    cases = []
    summary = {"scope": "Two real headless Unity Windows players on one PC; no phone/second physical PC/full gameplay claim", "player": str(player.relative_to(ROOT)), "backend_before": before}

    def launch(name, room, role, scenario, endpoint="ws://127.0.0.1:8000", width=960, height=540):
        report = run / (name + ".json")
        args = [str(player), "-batchmode", "-nographics", "-screen-fullscreen", "0", "-screen-width", str(width), "-screen-height", str(height),
                "-logFile", str(run / (name + ".player.log")), "-rb-probe", "-rb-workspace", str(ROOT),
                "-rb-endpoint", endpoint, "-rb-room", room, "-rb-role", role, "-rb-scenario", scenario, "-rb-evidence", str(report)]
        startup = None
        if os.name == "nt":
            startup = subprocess.STARTUPINFO()
            startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
            startup.wShowWindow = subprocess.SW_HIDE
        process = subprocess.Popen(args, cwd=player.parent, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, startupinfo=startup)
        children.append(process)
        return process, report

    def connected(child):
        process, report = child
        deadline = time.monotonic() + 18
        while not Path(str(report) + ".connected").is_file():
            if process.poll() is not None or time.monotonic() > deadline:
                raise RuntimeError(f"{report.stem}: no real connection marker before deadline")
            time.sleep(.1)

    def collect(child):
        process, report = child
        code = process.wait(timeout=35)
        if not report.exists():
            raise RuntimeError(f"{report.stem}: player exit {code}, no evidence report; inspect filtered player errors")
        data = json.loads(report.read_text(encoding="utf-8-sig"))
        if code != 0 or data["result"] != "PASS":
            raise RuntimeError(f"{report.stem}: {data['result']} {data['reason']}")
        return data

    try:
        room = "N" + uuid.uuid4().hex[:8].upper()
        defender = launch("exchange-def", room, "def", "exchange")
        connected(defender)
        attacker = launch("exchange-att", room, "att", "exchange", width=1280, height=720)
        defense, attack = collect(defender), collect(attacker)
        assert defense["pid"] != attack["pid"]
        assert defense["snapshot"] == attack["snapshot"], "Different authoritative snapshots"
        assert attack["sample_snapshot_verified"] and attack["shot_shape_color_target_verified"]
        for row in defense["snapshot"]["m"]:
            expected = [(row[2] - .5) * .6, .035, (.5 - row[3]) * .9]
            own = defense["marker_positions"][str(row[0])]
            remote = attack["marker_positions"][str(row[0])]
            assert all(abs(a-b) < .0001 for a,b in zip(own,expected)), "Defender marker projection differs"
            assert abs(remote[0]-expected[0]) < .0001 and abs(remote[1]-expected[1]) < .0001
            assert abs(remote[2]-expected[2]) <= row[6] * .9 * .25 + .0001, "Attacker extrapolation differs"
        cases.append({"case": "two_unity_clients_exchange", "result": "PASS", "room": room, "different_pids": True, "same_snapshot": True,
                      "states_sent": defense["states_sent"], "states_received": attack["states_received"], "spawn_received": defense["spawn_received"],
                      "shot_received": attack["shot_received"], "end_win": attack["win"], "peer_left": defense["other_left"], "scene_marker_positions_verified": True})
        print(json.dumps(cases[-1]), flush=True)

        room = "N" + uuid.uuid4().hex[:8].upper()
        holder = launch("duplicate-holder", room, "def", "hold")
        connected(holder)
        duplicate = launch("duplicate-rejected", room, "def", "expect_full")
        rejected, original = collect(duplicate), collect(holder)
        assert rejected["full"] and not rejected["ready_events"] and not original["ready_events"]
        cases.append({"case": "duplicate_role_full", "result": "PASS"})
        print(json.dumps(cases[-1]), flush=True)

        room = "N" + uuid.uuid4().hex[:8].upper()
        defender = launch("disconnect-def", room, "def", "disconnect")
        connected(defender)
        attacker = launch("disconnect-att", room, "att", "disconnect")
        defense, attack = collect(defender), collect(attacker)
        assert defense["other_left"] and defense["ended"]
        cases.append({"case": "disconnect_left_stops_sync", "result": "PASS"})
        print(json.dumps(cases[-1]), flush=True)

        with socket.socket() as reservation:
            reservation.bind(("127.0.0.1", 0))
            unused_port = reservation.getsockname()[1]
        failure = collect(launch("unavailable", "NOHOST", "def", "expect_failure", f"ws://127.0.0.1:{unused_port}"))
        assert failure["reason"] == "connection_failure_observed" and failure["ready_events"] == 0
        cases.append({"case": "unavailable_endpoint_fails_without_ready", "result": "PASS"})
        print(json.dumps(cases[-1]), flush=True)
        deadline = time.monotonic() + 5
        while True:
            after = health()
            if after["rooms"] == 0: break
            if time.monotonic() >= deadline: raise RuntimeError("Room count did not return to zero")
            time.sleep(.1)
        summary.update(result="PASS", cases=cases, backend_after=after)
    except Exception as error:
        summary.update(result="FAIL", cases=cases, error_type=type(error).__name__, error=str(error))
    finally:
        for process in children:
            if process.poll() is None:
                process.terminate()
                try: process.wait(timeout=3)
                except subprocess.TimeoutExpired:
                    process.kill(); process.wait(timeout=3)
        with (run / "summary.json").open("x", encoding="utf-8") as output:
            json.dump(summary, output, indent=2)
    print(json.dumps({"result": summary["result"], "evidence": str(run.relative_to(ROOT)), "cases": len(cases), "error": summary.get("error")}), flush=True)
    raise SystemExit(0 if summary["result"] == "PASS" else 1)


if __name__ == "__main__":
    main()
