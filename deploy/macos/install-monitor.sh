#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
AGENT="$ROOT/agent/Ispvu.Agent.dll"
PLIST="$HOME/Library/LaunchAgents/com.afrosoftware.ispvu.agent.plist"
mkdir -p "$HOME/Library/LaunchAgents"
cat > "$PLIST" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>Label</key><string>com.afrosoftware.ispvu.agent</string>
  <key>ProgramArguments</key><array><string>/usr/local/share/dotnet/dotnet</string><string>$AGENT</string></array>
  <key>WorkingDirectory</key><string>$ROOT/agent</string>
  <key>RunAtLoad</key><true/>
  <key>KeepAlive</key><true/>
</dict></plist>
EOF
launchctl unload "$PLIST" 2>/dev/null || true
launchctl load "$PLIST"
echo "ISPvu Monitor installed for the current user."

