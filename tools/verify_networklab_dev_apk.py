"""Read-only inspection of the separate NetworkLab development APK; no device PASS claim."""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import re
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
ANDROID = Path(r"C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\PlaybackEngines\AndroidPlayer")
PACKAGE = "com.runebound.sketchdefense.networklab.dev"


def command(arguments):
    result = subprocess.run([str(x) for x in arguments], capture_output=True, text=True,
                            encoding="utf-8", errors="replace", timeout=90, check=True)
    return result.stdout


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    args = parser.parse_args()
    apk = args.apk.resolve()
    if not apk.is_file() or not apk.is_relative_to(ROOT):
        raise ValueError("Expected an existing APK inside the workspace")
    aapt = ANDROID / "SDK/build-tools/36.0.0/aapt.exe"
    badging = command([aapt, "dump", "badging", apk])
    manifest = command([aapt, "dump", "xmltree", apk, "AndroidManifest.xml"])

    def boolean_attribute(name):
        match = re.search(r"android:" + name + r"\([^)]*\)=\(type 0x12\)(0x[0-9a-fA-F]+)", manifest)
        return None if match is None else int(match[1], 16) != 0

    package = re.search(r"^package: name='([^']+)'", badging, re.MULTILINE)[1]
    label = re.search(r"^application-label:'([^']+)'", badging, re.MULTILINE)[1]
    signature = command([ANDROID / "OpenJDK/bin/java.exe", "-jar", ANDROID / "SDK/build-tools/36.0.0/lib/apksigner.jar",
                         "verify", "--verbose", apk])
    with zipfile.ZipFile(apk) as archive:
        crc_ok = archive.testzip() is None
        initializers = json.loads(archive.read("assets/bin/Data/RuntimeInitializeOnLoads.json"))["root"]
        diagnostic = [x for x in initializers if x["className"] == "NetworkLabDevelopmentDiagnostics"]
        arm64_il2cpp = "lib/arm64-v8a/libil2cpp.so" in archive.namelist()
        network_security_resources = [x for x in archive.namelist() if x.startswith("res/xml/") and "network_security" in x]
    checks = {
        "separate_package": package == PACKAGE,
        "clear_dev_label": label == "Runebound NetworkLab DEV",
        "debuggable": boolean_attribute("debuggable") is True,
        "internet_permission": "android.permission.INTERNET" in badging,
        "arm64_il2cpp": arm64_il2cpp,
        "zip_crc": crc_ok,
        "signature_v2": "Verified using v2 scheme (APK Signature Scheme v2): true" in signature,
        "android_dev_diagnostic_registered": bool(diagnostic),
    }
    report = {
        "scope": "APK packaging/configuration only; Android WS/USB/UI require device evidence",
        "apk": apk.relative_to(ROOT).as_posix(), "bytes": apk.stat().st_size,
        "sha256": hashlib.sha256(apk.read_bytes()).hexdigest(),
        "package": package, "label": label, "checks": checks,
        "uses_cleartext_traffic": boolean_attribute("usesCleartextTraffic"),
        "network_security_config_attribute": "android:networkSecurityConfig" in manifest,
        "network_security_resources": network_security_resources,
        "diagnostic_initializers": diagnostic,
        "result": "PASS" if all(checks.values()) else "FAIL",
    }
    output = ROOT / "evidence/local" / ("networklab-dev-apk-" + dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ") + ".json")
    with output.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2)
    print(json.dumps({**report, "evidence": output.relative_to(ROOT).as_posix()}, indent=2))
    raise SystemExit(0 if report["result"] == "PASS" else 1)


if __name__ == "__main__":
    main()
