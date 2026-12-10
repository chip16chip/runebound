"""Day 3: two real Windows game players play full online matches against each other on one PC.

Each player is started with -rb-match, which replaces only the human hand (menu choices, summon, fire);
room server, rules, state/shot/end messages and run saving are the real ones. The backend on
127.0.0.1:8000 must already be running (docker-compose.cloud.yml for TiDB). Only processes started here
are stopped. Evidence goes to a new folder under evidence/local.

Scenarios (room codes get a unique suffix per run):
  defwin  defender shoots, attacker sends a few small monsters -> defender must win on time, 1 run saved
  attwin  defender never shoots, attacker summons the strongest monster it can -> attacker wins, 1 run saved
  defleave / attleave  that side leaves 20 s into the match -> other side is told and wins by forfeit,
                       1 run saved with the stayer as winner, no exception
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
from pathlib import Path
import subprocess
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
SCENARIOS = {
    "defwin": dict(plan="defwin", leave=None, expect="def"),
    "attwin": dict(plan="attwin", leave=None, expect="att"),
    "defleave": dict(plan="defwin", leave="def", expect="att"),
    "attleave": dict(plan="defwin", leave="att", expect="def"),
}


HTTP_BASE = "http://127.0.0.1:8000"
WS_BASE = "ws://127.0.0.1:8000"


def get(path):
    with urllib.request.urlopen(HTTP_BASE + path, timeout=30) as response:
        return json.load(response)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--player", type=Path, required=True)
    parser.add_argument("--scenarios", default="defwin,attwin,defleave,attleave")
    parser.add_argument("--parallel", type=int, default=2, help="matches run at the same time")
    parser.add_argument("--server", default="ws://127.0.0.1:8000",
                        help="Day 4: room server, e.g. wss://runebound-server.onrender.com for the cloud")
    options = parser.parse_args()
    global HTTP_BASE, WS_BASE
    WS_BASE = options.server.rstrip("/")
    HTTP_BASE = WS_BASE.replace("wss://", "https://", 1).replace("ws://", "http://", 1)
    player = options.player.resolve()
    if not player.is_file() or not player.is_relative_to(ROOT):
        raise ValueError("Expected an existing player inside the workspace")
    health = get("/health")
    if not health["ok"] or not health["database_configured"]:
        raise RuntimeError("Backend must be healthy with a database")
    stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    run = ROOT / "evidence/local" / ("day3-match-" + stamp)
    run.mkdir(parents=True, exist_ok=False)
    suffix = stamp[9:15]
    names = [n.strip() for n in options.scenarios.split(",") if n.strip()]
    results = []

    def launch(name, room, role, plan, leave_after):
        args = [str(player), "-screen-fullscreen", "0", "-screen-width", "640", "-screen-height", "360",
                "-logFile", str(run / f"{name}-{role}.player.log"), "-rb-match", "-rb-endpoint", WS_BASE,
                "-rb-room", room, "-rb-role", role, "-rb-plan", plan, "-rb-timeout", "200",
                "-rb-evidence", str(run / f"{name}-{role}.json")]
        if leave_after is not None: args += ["-rb-leave-after", str(leave_after)]
        return subprocess.Popen(args, cwd=player.parent, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    for batch_start in range(0, len(names), options.parallel):
        batch = names[batch_start:batch_start + options.parallel]
        children = []
        for name in batch:
            spec = SCENARIOS[name]
            room = (name[:5].upper() + suffix)[:12]
            for role in ("def", "att"):
                leave_after = 20 if spec["leave"] == role else None
                children.append(launch(name, room, role, spec["plan"], leave_after))
                time.sleep(1.5)
            results.append(dict(name=name, room=room, **spec))
        deadline = time.monotonic() + 240
        for child in children:
            try: child.wait(timeout=max(1, deadline - time.monotonic()))
            except subprocess.TimeoutExpired:
                child.kill(); child.wait()

    time.sleep(2)
    runs = get("/api/runs")["runs"]
    ok_all = True
    for result in results:
        reports = {}
        for role in ("def", "att"):
            path = run / f"{result['name']}-{role}.json"
            reports[role] = json.loads(path.read_text(encoding="utf-8")) if path.exists() else None
        saved = [r for r in runs if r.get("room") == result["room"]]
        checks = {}
        checks["both_reports"] = all(reports.values())
        if checks["both_reports"]:
            d, a = reports["def"], reports["att"]
            checks["both_ready"] = d["ready"] and a["ready"]
            checks["no_exceptions"] = d["exceptions"] == 0 and a["exceptions"] == 0
            checks["one_run_saved"] = len(saved) == 1 and saved[0]["winner"] == result["expect"] and saved[0]["mode"] == "multiplayer"
            if not result["leave"]:
                checks["both_ended"] = d["ended"] and a["ended"]
                checks["same_winner"] = d["defender_won"] == a["defender_won"] == (result["expect"] == "def")
                checks["states_flowed"] = d["states_sent"] > 100 and a["states_received"] > 100
            else:
                stayer = a if result["leave"] == "def" else d
                leaver = d if result["leave"] == "def" else a
                checks["leaver_left"] = leaver["left_mid_match"]
                checks["leaver_lost"] = leaver["stopped"] and not leaver["ended"]
                checks["stayer_won_by_forfeit"] = (stayer["ended"] and stayer.get("forfeit_win") is True
                                                   and stayer["defender_won"] == (result["expect"] == "def")
                                                   and any("other_left" in x for x in stayer["log"]))
        result["checks"] = checks
        result["passed"] = bool(checks) and all(checks.values())
        result["runs_saved"] = saved
        result["summary"] = {role: (None if r is None else {k: r.get(k) for k in ("ready", "ended", "stopped", "forfeit_win", "defender_won", "score", "gate_hp", "match_s", "shots_fired", "summons", "states_sent", "states_received", "exceptions")}) for role, r in reports.items()}
        ok_all &= result["passed"]
    summary = {"scope": "Two real Windows game players on one PC, automated hands (-rb-match); backend " + json.dumps(health),
               "player": str(player.relative_to(ROOT)), "results": results, "passed": ok_all}
    (run / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    for result in results:
        print(result["name"], result["room"], "PASS" if result["passed"] else "FAIL", json.dumps(result["checks"]))
        print("   ", json.dumps(result["summary"], ensure_ascii=False))
    print("evidence:", run.relative_to(ROOT))
    return 0 if ok_all else 1


if __name__ == "__main__":
    raise SystemExit(main())
