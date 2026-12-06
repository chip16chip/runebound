"""Inspect the packaged APK, including the ARCore runtime registration regression.

Read-only inspection; never patches an APK, generated Library files or models.
This is artifact validation, not a substitute for a real AR device test.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    parser.add_argument("--require-fixes", action="store_true")
    options = parser.parse_args()
    apk = options.apk.resolve()
    if not apk.is_relative_to(ROOT) or not apk.is_file():
        raise ValueError("Expected an existing APK inside the workspace")
    with zipfile.ZipFile(apk) as archive:
        assert archive.testzip() is None, "APK ZIP CRC failed"
        files = set(archive.namelist())
        for library in ["libUnityARCore.so", "libarcore_sdk_c.so", "libarcore_sdk_jni.so"]:
            assert f"lib/arm64-v8a/{library}" in files, library
        entries = json.loads(archive.read("assets/bin/Data/RuntimeInitializeOnLoads.json"))["root"]
        arcore = [entry for entry in entries if entry["assemblyName"] == "Unity.XR.ARCore"]
        appui = [entry for entry in entries if entry["assemblyName"] == "Unity.AppUI"]
        expected = {"ARCoreSessionSubsystem", "ARCoreCameraSubsystem", "ARCorePlaneSubsystem", "ARCoreRaycastSubsystem", "ARCoreAnchorSubsystem"}
        registered = {entry["className"] for entry in arcore}
        fixed = expected <= registered and not appui
        report = {
            "scope": "APK artifact inspection only; AR/camera/touch on phone still require device evidence",
            "apk": apk.relative_to(ROOT).as_posix(),
            "bytes": apk.stat().st_size,
            "sha256": hashlib.sha256(apk.read_bytes()).hexdigest(),
            "zip_crc": "PASS", "arm64_arcore_libraries": "PASS",
            "arcore_runtime_initializers": arcore,
            "required_descriptors_registered": expected <= registered,
            "appui_runtime_initializers": appui,
            "registration_and_input_artifact_regression": "PASS" if fixed else "FAIL",
        }
    baseline = ROOT / "evidence/local/day1-fix-baseline.json"
    if baseline.exists():
        preserved = [entry for entry in json.loads(baseline.read_text(encoding="utf-8"))
                     if entry["path"].startswith("unity/Assets/_Runebound/Models/")
                     or entry["path"] in ["unity/Assets/_Runebound/Scripts/AI/RuneModelProbe.cs", "ml/train_runes.py", "unity/Packages/manifest.json", "unity/Packages/packages-lock.json"]]
        changed = [entry["path"] for entry in preserved
                   if hashlib.sha256((ROOT / entry["path"]).read_bytes()).hexdigest() != entry["sha256"]]
        report["preserved_onnx_pipeline_and_packages"] = "PASS" if not changed else "FAIL"
        report["unexpected_changes"] = changed
        assert not changed, "Previously passing ONNX pipeline/packages changed"
    output = ROOT / "evidence/local" / ("apk-device-fix-" + dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ") + ".json")
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2)
        stream.write("\n")
    print(json.dumps({**report, "evidence": output.relative_to(ROOT).as_posix()}, indent=2))
    if options.require_fixes and not fixed:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
