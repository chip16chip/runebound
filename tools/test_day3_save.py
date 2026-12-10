"""Day 3: saving a finished match while the server is unreachable, then sending it later.

Step 1 stops the backend container, finishes one offline match in a real Windows player (-rb-save-probe
-rb-offline-match) and expects the match to be kept locally (PlayerPrefs) with a clear message.
Step 2 starts the backend again, starts the player once more and expects the start-up flush to send that
match (same UUID, so no duplicate), then opens Recent matches and takes a screenshot.
Uses docker-compose.cloud.yml (project runebound-cloud). Evidence goes to a new folder under evidence/local.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
from pathlib import Path
import re
import subprocess
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
COMPOSE = ["docker", "compose", "-p", "runebound-cloud", "-f", str(ROOT / "docker-compose.cloud.yml")]


def get(path):
    with urllib.request.urlopen("http://127.0.0.1:8000" + path, timeout=10) as response:
        return json.load(response)


def healthy():
    try: return get("/health")["ok"]
    except Exception: return False


def play(player, run, name, extra):
    report = run / f"{name}.json"
    args = [str(player), "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720",
            "-logFile", str(run / f"{name}.player.log"), "-rb-save-probe", "-rb-endpoint", "ws://127.0.0.1:8000",
            "-rb-evidence", str(report)] + extra
    subprocess.run(args, cwd=player.parent, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                   stderr=subprocess.DEVNULL, timeout=180)
    return json.loads(report.read_text(encoding="utf-8"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--player", type=Path, required=True)
    options = parser.parse_args()
    player = options.player.resolve()
    if not player.is_file() or not player.is_relative_to(ROOT):
        raise ValueError("Expected an existing player inside the workspace")
    stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    run = ROOT / "evidence/local" / ("day3-save-" + stamp)
    run.mkdir(parents=True, exist_ok=False)
    checks = {}

    subprocess.run(COMPOSE + ["stop", "backend"], check=True, capture_output=True)
    checks["backend_down"] = not healthy()
    offline = play(player, run, "1-offline", ["-rb-offline-match"])
    queued = [m.group(1) for line in offline["log"] for m in [re.search(r"run_queued id=([0-9a-f-]+)", line)] if m]
    checks["match_kept_locally"] = len(queued) == 1 and offline["pending_at_end"] >= 1
    checks["player_told"] = "Chưa lưu được" in offline.get("end_text", "")

    subprocess.run(COMPOSE + ["start", "backend"], check=True, capture_output=True)
    for _ in range(60):
        if healthy(): break
        time.sleep(1)
    checks["backend_up"] = healthy()
    online = play(player, run, "2-flush", ["-rb-screenshot", str(run / "recent-matches.png")])
    checks["flushed_on_start"] = online["pending_at_start"] >= 1 and online["pending_after_flush"] == 0
    runs = get("/api/runs")["runs"]
    saved = [r for r in runs if queued and r["id"] == queued[0]]
    checks["saved_once_on_server"] = len(saved) == 1 and saved[0]["mode"] == "offline"
    checks["recent_matches_listed"] = "Offline" in online.get("runs_text", "") and (run / "recent-matches.png").is_file()
    checks["no_exceptions"] = offline["exceptions"] == 0 and online["exceptions"] == 0

    passed = all(checks.values())
    summary = {"player": str(player.relative_to(ROOT)), "queued_id": queued[0] if queued else None,
               "saved": saved, "checks": checks, "passed": passed}
    (run / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print("PASS" if passed else "FAIL", json.dumps(checks))
    print("evidence:", run.relative_to(ROOT))
    return 0 if passed else 1


if __name__ == "__main__":
    raise SystemExit(main())
