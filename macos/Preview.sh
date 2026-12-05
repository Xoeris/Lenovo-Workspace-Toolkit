#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$SCRIPT_DIR"

echo "Building Lenovo Workspace Toolkit for macOS..."
dotnet build LenovoWorkspaceToolkit.sln -c Debug

echo "Launching Lenovo Workspace Toolkit..."
exec dotnet run --project LenovoWorkspaceToolkit.Avalonia/LenovoWorkspaceToolkit.Avalonia.csproj --no-build
