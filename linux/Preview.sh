#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)" pwd)"
cd "$SCRIPT_DIR"

echo "Building Lenovo Workspace Toolkit..."
dotnet build LenovoWorkspaceToolkit.sln -c Debug

APP_BIN="$SCRIPT_DIR/desktop/LenovoWorkspaceToolkit.App/bin/Debug/net8.0/LenovoWorkspaceToolkit"

# Allow root to connect to X11/XWayland display if xhost is available
if command -v xhost >/dev/null 2>&1 && [ -n "${DISPLAY:-}" ]; then
    xhost +SI:localuser:root >/dev/null 2>&1 || true
fi

echo "Launching Lenovo Workspace Toolkit as root (for /sys/module/legion_laptop access)..."
if [ -t 0 ] && command -v sudo >/dev/null 2>&1; then
    if [ ! -d "/sys/module/legion_laptop" ] && [ -x "$SCRIPT_DIR/linux/install-legion-module.sh" ]; then
        echo "legion_laptop kernel module not loaded — auto-installing..."
        sudo "$SCRIPT_DIR/linux/install-legion-module.sh" || true
    fi
    exec sudo -E env \
        DISPLAY="${DISPLAY:-:0}" \
        XAUTHORITY="${XAUTHORITY:-$HOME/.Xauthority}" \
        WAYLAND_DISPLAY="${WAYLAND_DISPLAY:-}" \
        XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/run/user/$(id -u)}" \
        "$APP_BIN"
elif command -v pkexec >/dev/null 2>&1; then
    exec pkexec env \
        DISPLAY="${DISPLAY:-:0}" \
        XAUTHORITY="${XAUTHORITY:-$HOME/.Xauthority}" \
        WAYLAND_DISPLAY="${WAYLAND_DISPLAY:-}" \
        XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/run/user/$(id -u)}" \
        "$APP_BIN"
else
    exec "$APP_BIN"
fi
