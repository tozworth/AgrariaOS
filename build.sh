#!/usr/bin/env bash
# Keep the development shortcut: build and install unless --no-deploy is supplied.
set -euo pipefail
cd "$(dirname "$0")"

args=(build AgrariaOS.csproj -c Release)
if [[ -n "${GAME_PATH:-}" ]]; then
  args+=("-p:GamePath=$GAME_PATH")
fi

case "$#:${1:-}" in
  0:)
    if pgrep -x "Stardew Valley" >/dev/null || pgrep -x "StardewModdingAPI" >/dev/null || pgrep -x "StardewValley" >/dev/null; then
      echo "Exit Stardew before deploying, or use --no-deploy to package only." >&2
      exit 1
    fi
    args+=("-p:EnableModDeploy=true")
    ;;
  1:--no-deploy) ;;
  *) echo "Usage: ./build.sh [--no-deploy]" >&2; exit 2 ;;
esac

exec dotnet "${args[@]}"
