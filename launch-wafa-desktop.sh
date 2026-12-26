#!/usr/bin/env bash
set -euo pipefail

APP_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DIST_DLL="$APP_DIR/dist/desktop/Wafa.Web.Mvc.dll"
CONTENT_DIR="$APP_DIR/Wafa.Web.Mvc"
PORT="${WAFA_PORT:-5055}"
URL="http://localhost:$PORT"
SERVER_PID=""

cleanup() {
    if [[ -n "$SERVER_PID" ]] && kill -0 "$SERVER_PID" 2>/dev/null; then
        kill "$SERVER_PID" 2>/dev/null || true
    fi
}
trap cleanup EXIT

if [[ ! -f "$DIST_DLL" ]]; then
    HOME=/tmp/dotnet_home NUGET_PACKAGES=/tmp/nuget_packages dotnet publish "$APP_DIR/Wafa.Web.Mvc/Wafa.Web.Mvc.csproj" -c Release -o "$APP_DIR/dist/desktop" --no-restore
fi

# Start server if port is not already listening
if ! curl -sSf "$URL/Account/Login" >/dev/null 2>&1; then
    cd "$CONTENT_DIR"
    dotnet "$DIST_DLL" --urls "$URL" >/tmp/wafa-desktop.log 2>&1 &
    SERVER_PID=$!

    for _ in $(seq 1 30); do
        if curl -sSf "$URL/Account/Login" >/dev/null 2>&1; then
            break
        fi
        sleep 0.5
    done
fi

if command -v chromium >/dev/null 2>&1; then
    chromium --app="$URL" --user-data-dir="$HOME/.cache/wafa-desktop" --class=WafaInventory --window-size=1360,860 --disable-background-networking >/dev/null 2>&1
elif command -v google-chrome >/dev/null 2>&1; then
    google-chrome --app="$URL" --user-data-dir="$HOME/.cache/wafa-desktop" --class=WafaInventory --window-size=1360,860 --disable-background-networking >/dev/null 2>&1
elif command -v firefox >/dev/null 2>&1; then
    firefox --new-window "$URL"
else
    xdg-open "$URL"
fi
