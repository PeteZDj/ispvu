#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
AGENT="$ROOT/agent/Ispvu.Agent.dll"
UNIT_DIR="$HOME/.config/systemd/user"
mkdir -p "$UNIT_DIR"
cat > "$UNIT_DIR/ispvu-agent.service" <<EOF
[Unit]
Description=ISPvu private internet performance monitor
After=network-online.target

[Service]
ExecStart=/usr/bin/dotnet "$AGENT"
WorkingDirectory=$ROOT/agent
Restart=on-failure
RestartSec=10

[Install]
WantedBy=default.target
EOF
systemctl --user daemon-reload
systemctl --user enable --now ispvu-agent.service
echo "ISPvu Monitor installed for the current user."

