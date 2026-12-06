"""Small, session-scoped client for the user's existing localhost Unity MCP server.

No server installation, session-token files, tunnel, or firewall changes.
Pass a JSON array of {resource: URI}, {schema: [names]}, or
{tool: name, args: {...}} commands on stdin. Mutations require an exact instance.
"""
from __future__ import annotations

import argparse
import json
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path


class UnityMcp:
    def __init__(self, instance: str | None = None):
        self.headers = {
            "Content-Type": "application/json",
            "Accept": "application/json, text/event-stream",
        }
        self.sequence = 0
        self.instance = instance
        self.request("initialize", {
            "protocolVersion": "2024-11-05", "capabilities": {},
            "clientInfo": {"name": "runebound-workspace", "version": "1.0"},
        })
        self.request("notifications/initialized", notification=True)
        if instance:
            self.call("set_active_instance", {"instance": instance})
            self.resource("mcpforunity://custom-tools")
            project = self.resource("mcpforunity://project/info")
            if not isinstance(project, dict):
                raise RuntimeError("Unity project info is temporarily unavailable (build/domain reload); no operation executed")
            expected = (Path(__file__).resolve().parents[1] / "unity").resolve()
            root = project.get("data", project).get("projectRoot")
            if root is None:
                root = project.get("data", project).get("projectPath")
            if root is None or Path(root).resolve() != expected:
                raise RuntimeError(f"Refusing commands: Unity project root is not {expected}")

    def request(self, method: str, params: dict | None = None, notification=False):
        self.sequence += 1
        payload = {"jsonrpc": "2.0", "method": method}
        if not notification:
            payload["id"] = self.sequence
        if params is not None:
            payload["params"] = params
        request = urllib.request.Request(
            "http://127.0.0.1:8080/mcp", data=json.dumps(payload).encode(),
            headers=self.headers, method="POST",
        )
        try:
            with urllib.request.urlopen(request, timeout=55) as response:
                session = response.headers.get("Mcp-Session-Id")
                if session:
                    self.headers["Mcp-Session-Id"] = session
                body = response.read().decode("utf-8")
        except urllib.error.HTTPError as error:
            raise RuntimeError(f"MCP HTTP {error.code}: {error.reason}") from None
        if not body.strip():
            return None
        if body.lstrip().startswith("{"):
            message = json.loads(body)
        else:
            events = [json.loads(line[5:].strip()) for line in body.splitlines()
                      if line.startswith("data:") and line[5:].strip()]
            message = next((item for item in events if item.get("id") == self.sequence), None)
        if message is None:
            raise RuntimeError("MCP response did not include the requested JSON-RPC result")
        if "error" in message:
            raise RuntimeError(json.dumps(message["error"], ensure_ascii=False))
        return message.get("result")

    @staticmethod
    def decode_content(result):
        if not isinstance(result, dict):
            raise RuntimeError("Unity MCP returned no content while Editor was busy; no operation executed")
        content = result.get("contents", result.get("content", []))
        decoded = []
        for block in content:
            if "text" in block:
                try:
                    decoded.append(json.loads(block["text"]))
                except json.JSONDecodeError:
                    decoded.append(block["text"])
        if len(decoded) == 1:
            return decoded[0]
        return decoded or result

    def resource(self, uri):
        return self.decode_content(self.request("resources/read", {"uri": uri}))

    def call(self, name, arguments):
        if name in {"execute_code", "unity_reflect", "manage_build"} and arguments.get("action") not in {"status", "cancel"}:
            deadline = time.monotonic() + 40
            while True:
                state = self.resource("mcpforunity://editor/state").get("data", {})
                if state.get("advice", {}).get("ready_for_tools"):
                    break
                if time.monotonic() >= deadline:
                    raise RuntimeError("Unity is not ready; no requested operation was executed")
                time.sleep(0.5)
        result = self.request("tools/call", {"name": name, "arguments": arguments})
        decoded = self.decode_content(result)
        if result.get("isError") or isinstance(decoded, dict) and decoded.get("success") is False:
            raise RuntimeError(json.dumps(decoded, ensure_ascii=False))
        return decoded


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--instance")
    options = parser.parse_args()
    commands = json.load(sys.stdin)
    client = UnityMcp(options.instance)
    for command in commands:
        if "resource" in command:
            result = client.resource(command["resource"])
        elif "schema" in command:
            names = command["schema"]
            tools = client.request("tools/list", {}).get("tools", [])
            result = [{"name": tool["name"], "description": tool.get("description"),
                       "inputSchema": tool["inputSchema"]} for tool in tools if tool["name"] in names]
        elif "tool" in command:
            if not options.instance:
                raise RuntimeError("Tool calls require --instance to pin the intended Unity project")
            result = client.call(command["tool"], command.get("args", {}))
        else:
            raise ValueError("Expected resource, schema, or tool command")
        if command.get("resource") == "mcpforunity://instances" and isinstance(result, dict):
            for instance in result.get("instances", []):
                instance.pop("session_id", None)
        print(json.dumps({"command": command, "result": result}, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(f"Unity MCP: {error}", file=sys.stderr)
        raise SystemExit(1)
