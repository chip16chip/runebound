"""Hard deadline also covers event-loop startup and fixture teardown on Windows."""
import faulthandler
import os
import sys
import threading

import pytest


@pytest.fixture(autouse=True)
def test_deadline(request):
    seconds=float(os.getenv("RUNEB_TEST_TIMEOUT_S","20"))

    def expired():
        sys.__stderr__.write(f"\nTEST_TIMEOUT {request.node.nodeid} after {seconds}s\n")
        sys.__stderr__.flush()
        faulthandler.dump_traceback(file=sys.__stderr__,all_threads=True)
        os._exit(124)

    timer=threading.Timer(seconds,expired)
    timer.daemon=True
    timer.start()
    try:
        yield
    finally:
        timer.cancel()
