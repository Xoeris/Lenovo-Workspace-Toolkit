@echo off
setlocal
cd /d "%~dp0.."

echo Building Lenovo Workspace Toolkit...
dotnet build LenovoWorkspaceToolkit.sln -c Debug
if errorlevel 1 (
    echo Build failed.
    pause
    exit /b 1
)

echo Launching Lenovo Workspace Toolkit...
dotnet run --project LenovoWorkspaceToolkit.Avalonia\LenovoWorkspaceToolkit.Avalonia.csproj --no-build
endlocal
