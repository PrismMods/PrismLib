#!/usr/bin/env bash
# A Facet that differs from the last published one must carry a higher version.
#
#   ./tools/check-facet.sh lib/Facet.<minor>.dll
#
# PrismBootstrap.SyncUi replaces only a copy with a LOWER version. A changed Facet under the same
# number stays out of an older mod's folder while the new PrismLib.UI goes in, and that PrismLib.UI
# then calls members the old Facet lacks. (0.2.1 was built five different ways before 0.2.2.)
# "Published" is the feed as committed: release.sh may already have rewritten the one on disk.
set -euo pipefail
NEW=$(cd "$(dirname "${1:?usage: check-facet.sh <Facet dll>}")" && pwd)/$(basename "$1")
cd "$(dirname "$0")/.."
NAME=$(basename "$NEW")
PUB=v$(git show HEAD:prismlib.json | jq -r .version)
git rev-parse -q --verify "refs/tags/$PUB" >/dev/null || { echo "tag $PUB is missing here: git fetch --tags" >&2; exit 1; }
git cat-file -e "$PUB:lib/$NAME" 2>/dev/null || { echo "$NAME is new since $PUB"; exit 0; }

OLD=$(mktemp)
trap 'rm -f "$OLD"' EXIT
git show "$PUB:lib/$NAME" > "$OLD"
if cmp -s "$OLD" "$NEW"; then echo "$NAME is the one $PUB shipped"; exit 0; fi
ver() { monodis --assembly "$1" | awk '/^Version:/ {print $2}'; }
A=$(ver "$OLD"); B=$(ver "$NEW")
[ -n "$A" ] && [ -n "$B" ] || { echo "cannot read the version of $NAME" >&2; exit 1; }
if [ "$A" = "$B" ] || [ "$(printf '%s\n%s\n' "$A" "$B" | sort -V | tail -1)" != "$B" ]; then
    echo "$NAME changed since $PUB but its version did not go up ($A, now $B)." >&2
    echo "Raise <Version> in Facet/Facet.csproj, commit it, then run tools/update-facet.sh." >&2
    exit 1
fi
echo "$NAME $A -> $B since $PUB"
