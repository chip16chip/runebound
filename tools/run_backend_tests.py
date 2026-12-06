"""Run backend tests with an independent 90-second suite deadline.

On this Windows host, use the approved non-sandbox execution context: the
restricted sandbox blocks asyncio's internal loopback socketpair at startup.
No external service or real database is used by these unit tests.
"""
from pathlib import Path
import faulthandler
import os
import sys
import threading

import pytest


def main():
    os.chdir(Path(__file__).resolve().parents[1])
    faulthandler.enable()

    def expired():
        sys.__stderr__.write("\nSUITE_TIMEOUT backend tests exceeded 90 seconds\n")
        sys.__stderr__.flush()
        faulthandler.dump_traceback(file=sys.__stderr__,all_threads=True)
        os._exit(124)

    timer=threading.Timer(90,expired)
    timer.daemon=True
    timer.start()
    try:
        return pytest.main(["backend/tests","-q","-p","no:cacheprovider",*sys.argv[1:]])
    finally:
        timer.cancel()


if __name__=="__main__":
    raise SystemExit(main())
