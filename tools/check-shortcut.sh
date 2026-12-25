#!/usr/bin/env bash
# bootstrap/PrismShortcut.cs, which every mod copies: what it records, shows and answers to.
set -euo pipefail
cd "$(dirname "$0")/.."
mcs -out:/tmp/prismshortcuttest.exe tools/ShortcutTest.cs bootstrap/PrismShortcut.cs
mono /tmp/prismshortcuttest.exe
