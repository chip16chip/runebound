"""Print a reviewable LAN development plan. Never executes Docker/firewall commands."""
from __future__ import annotations

import argparse
import ipaddress
import json


def private_v4(value):
    address = ipaddress.IPv4Address(value)
    ranges = [ipaddress.IPv4Network(network) for network in ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"]]
    if not any(address in network for network in ranges):
        raise argparse.ArgumentTypeError("Expected an RFC1918 private IPv4 address")
    return str(address)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ip", type=private_v4, required=True)
    parser.add_argument("--phone-ip", type=private_v4)
    args = parser.parse_args()
    remote = args.phone_ip or "LocalSubnet"
    print(json.dumps({
        "plan_only": True, "executed": False,
        "approval_required_before_lan_binding_or_firewall": True,
        "verify_before_start": ["IP is currently assigned to PC Wi-Fi", "Windows network profile is Private", "Phone and PC share Wi-Fi without AP/client isolation", "Android player includes NetworkLab and is a development build"],
        "endpoint_for_both_clients": f"ws://{args.ip}:8000",
        "compose_preview": [f"$env:RUNEB_LAN_IP='{args.ip}'", "docker compose --env-file .env.docker.local -p runebound-day1 -f docker-compose.yml -f docker-compose.lan.dev.yml up -d --no-deps backend"],
        "firewall_preview": f"New-NetFirewallRule -Name 'Runebound-Day1-Dev-8000' -DisplayName 'Runebound Day1 LAN development' -Direction Inbound -Protocol TCP -LocalPort 8000 -LocalAddress {args.ip} -RemoteAddress {remote} -Profile Private -Action Allow",
        "rollback_preview": ["Remove-NetFirewallRule -Name 'Runebound-Day1-Dev-8000'", "docker compose --env-file .env.docker.local -p runebound-day1 -f docker-compose.yml up -d --no-deps backend"],
        "unchanged": ["MySQL has no host port", "No router forwarding, tunnel or cloud", "Release client rejects WS and requires WSS"],
    }, indent=2))


if __name__ == "__main__":
    main()
