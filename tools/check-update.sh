#!/usr/bin/env bash
# Offline check of the rules a mod updates itself by (PrismLib.UI's UpdateFeed).
set -euo pipefail
cd "$(dirname "$0")/.."
GAME="${ADOFAI_ROOT:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice}"
JSON=$(find "$GAME" -maxdepth 6 -path '*/Managed/Newtonsoft.Json.dll' | head -1)
[ -n "$JSON" ] || { echo "no Newtonsoft.Json.dll under $GAME (set ADOFAI_ROOT?)" >&2; exit 1; }
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
cp "$JSON" "$(dirname "$JSON")/netstandard.dll" "$W/"
mcs -r:"$W/Newtonsoft.Json.dll" -r:System.IO.Compression.dll -r:"$W/netstandard.dll" -out:"$W/t.exe" tools/UpdateTest.cs PrismLib.UI/Toolkit/UpdateFeed.cs
rm "$W/netstandard.dll"   # the game's own; Mono has one
mono "$W/t.exe"
