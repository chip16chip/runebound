"""Bound the same AnyIO streams used by pinned Starlette 1.10 TestClient.

Its public WebSocket receive/send API has no timeout option. Keep this adapter
small and verify it when upgrading Starlette. The test-wide deadline separately
covers portal startup/teardown and a blocked event loop.
"""
from contextlib import contextmanager

import anyio


@contextmanager
def websocket(client,url,timeout=2):
    session=client.websocket_connect(url)

    async def receive():
        with anyio.fail_after(timeout):
            return await session._send_rx.receive()

    async def send(message):
        with anyio.fail_after(timeout):
            await session._receive_tx.send(message)

    session.receive=lambda:session.portal.call(receive)
    session.send=lambda message:session.portal.call(send,message)
    with session as connection:
        yield connection
