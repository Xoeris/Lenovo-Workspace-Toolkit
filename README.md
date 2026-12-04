# Lenovo Workspace Toolkit

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-11.2-0078D4.svg)](https://avaloniaui.net/)
[![Platform](https://img.shields.io/badge/Platform-Linux%20%7C%20Windows-22C55E.svg)](#prerequisites)

**Lenovo Workspace Toolkit** is an open-source, cross-platform hardware control center for **Lenovo Legion** and **Lenovo LOQ** laptops, written in **C# (.NET 8)** and **Avalonia UI 11**.

It faithfully ports the Windows 11 Fluent UI/UX design and workflow of [**LenovoLegionToolkit**](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit) from Windows-only WPF into cross-platform Avalonia, and pairs it with native Linux hardware control powered by [**LenovoLegionLinux**](https://github.com/johnfanv2/LenovoLegionLinux) (`legion_laptop` kernel module, `ideapad_acpi`, `platform-profile`, `hwmon`, `power_supply`, `leds`, and Linux `HIDIOCSFEATURE` USB HID).

---

## Table of Contents

1. [Features Overview](#features-overview)
2. [Linux Hardware & Sysfs Integration](#linux-hardware--sysfs-integration)
3. [Architecture & Project Structure](#architecture--project-structure)
4. [Prerequisites](#prerequisites)
5. [Quick Start & Building](#quick-start--building)
6. [Companion CLI (`lwt`)](#companion-cli-lwt)
7. [Configuration, Logs & Autostart](#configuration-logs--autostart)
8. [Troubleshooting](#troubleshooting)
9. [Roadmap](#roadmap)
10. [Credits & Acknowledgments](#credits--acknowledgments)
11. [License](#license)

---

## Features Overview

### 1. Fluent Cross-Platform Shell & XIME.Animation
- **Extended Client-Area Titlebar:** Custom draggable titlebar with integrated Fluent Minimize, Maximize/Restore, and Close caption buttons, plus:
  - **Log Button:** Opens the rolling diagnostic log file (`workspace.log`) directly.
  - **Device Model Pill:** Automatically detects your laptop model from `/sys/class/dmi/id` (e.g., `Legion Slim 5 16IRH8`, `LOQ 15IRX9`) and opens the **Device Information** modal dialog on click.
  - **Instant Theme Toggle:** Switch between Dark (`#1C1C1C` / `#242424` / `#2B2B2B`) and Light (`#F3F3F3` / `#F9F9F9` / `#FFFFFF`) Fluent palettes at any time.
- **NavigationStore Vertical Rail:** Compact vertical icon-above-label sidebar with active `#4CC2FF` accent pill indicator (`Dashboard`, `Keyboard`, `Battery`, `Actions`, `Macro`, `Downloads`, plus footer items `Settings`, `Donate`, `About`).
- **XIME.Animation & Smooth Scroll:**
  - Ported `SpringInterpolator` (damped harmonic oscillator), `MotionCurve`, and `MotionAnimator` from **XIME.Animation** for smooth 60fps spring fade + slide-up page transitions on sidebar navigation.
  - Built-in `SmoothScrollController` (`XIME Smooth Scroll`) for damped-inertia mouse wheel scrolling across all pages.

### 2. Dashboard & 4-Card Live Sensors (`SensorsControlV2`)
- **4-Card Real-Time Telemetry Strip (2s polling):**
  - **CPU:** Detected model name (`/proc/cpuinfo`), utilization (%), scaling core clock (GHz), Fan 1 speed (RPM), temperature (°C), and Intel/AMD RAPL package power draw (W).
  - **GPU:** Detected discrete GPU name (`lspci`), runtime power state (`Active` / `Powered Off`), Fan 2 speed (RPM), and core temperature (°C).
  - **Motherboard & Battery:** PCH temperature, AC adapter connection state (`AC Connected` / `On Battery`), and battery charge level with progress bar.
  - **RAM & Disk:** Live memory utilization (`Used / Total GB` from `/proc/meminfo`) and NVMe/SATA Disk 1 & Disk 2 temperatures (`hwmon` `nvme` / `drivetemp`).
- **Power Controls:**
  - **Power Mode:** `Quiet`, `Balance`, `Performance`, `Extreme`, and `Custom`.
  - **Dedicated Custom Mode (`GodModeWindow`):** Accessible via the gear button when `Custom` mode is selected. Includes:
    - CPU Short-Term (PL2) and Long-Term (PL1) wattage limits.
    - GPU Configurable TGP (cTGP) power limit.
    - **Maximum Fan Speed** toggle (immediate EC write via `fan_fullspeed` / `fan_mode`).
    - **Lock Fan Controller** toggle.
    - **Interactive WPF-Style 10-Point Fan Curve Graph (`FanCurveControl`):** Drag circular nodes vertically on the Temperature (°C) vs. RPM canvas and write directly to `legion_hwmon`.
  - **Battery Mode:** `Conservation` (60% cap), `Normal`, or `RapidCharge`.
  - **Overnight Battery Charging** & **Always on USB** (`Off`, `OnWhenSleeping`, `OnAlways`).
- **Graphics, Display & Audio Controls:**
  - **GPU Working Mode:** `Hybrid`, `Hybrid-iGPU Only`, `Hybrid-Auto`, and `dGPU Only`.
  - **Discrete GPU:** Live status indicator + `Deactivate` button (triggers PCI runtime suspend via `/sys/bus/pci/devices/0000:01:00.0/power/control=auto`).
  - **Overclock GPU:** Toggle + dedicated `OverclockWindow` modal for Core & Memory clock offsets.
  - **Refresh Rate:** Detects and switches display refresh rates via `xrandr`.
  - **Overdrive:** Hardware panel overdrive toggle.
  - **Microphone:** System microphone mute/unmute (`pactl` / `amixer`).
  - **Turn Off Monitors:** Immediate DPMS display sleep (`xset dpms force off`).
- **Input & Hardware Toggles:** `Fn Lock`, `Disable Win Key`, `Camera Power`, `Panel Y-Logo`, and `I/O Port` lights.

### 3. Battery Page
- Hero battery percentage and AC/charging status header.
- Detailed metric cards: **Battery temperature**, **Discharge rate**, **Minimum discharge rate**, **Maximum discharge rate**, **Current capacity (Wh)**, **Full charge capacity (Wh)**, **Design capacity (Wh)**, and **Cycle count**.

### 4. Keyboard Backlight & 4-Zone RGB
- Brightness & Speed sliders, Smooth Transition toggle, and `1–6` profile tabs.
- Visual Spectrum / LampArray per-key rainbow keyboard preview with Target Zone and Selection controls.
- **Linux Hardware Control:**
  - White keyboard backlight via `/sys/class/leds/*::kbd_backlight/brightness`.
  - **4-Zone RGB USB HID (`RgbKeyboardService`):** Sends 33-byte Lenovo HID Feature Reports (`0xCC, 0x16, ...`) using Linux `ioctl(HIDIOCSFEATURE)` directly to `/dev/hidraw*` (supporting ITE `048D:C984`, `048D:C982`, and compatible Lenovo RGB controllers).

### 5. Actions & Automation Engine
- Background `AutomationEngine` (`PeriodicTimer`) monitors AC power adapter connect/disconnect and low-battery transitions.
- Evaluates enabled `AutomationRule` pipelines top-to-bottom and executes hardware actions (`Power Mode`, `Battery Mode`) automatically with snackbar notifications.
- Includes `Quick Actions` section (`Toggle OSD`, `Deactivate GPU`).

### 6. Macros
- Exact Numpad (`7–9`, `4–6`, `1–3`, `0`) key selector paired with `Repeat`, `Ignore delays`, `Interrupt if another key was pressed`, and `Recording options` cards, backed by `MacroEngine`.

### 7. Two-Pane Settings Page
- **App Behavior:** `Autorun` (creates/removes XDG `~/.config/autostart/lenovo-workspace-toolkit.desktop`), `Minimize to tray`, `Minimize on close`, `Lock Window Size`, `Pin to Top`, `Compact Mode`.
- **Appearance:** Multi-language selector (`English`, `Bahasa Indonesia`, `日本語`, `简体中文`, `Deutsch`, `Español`), `Theme` (`System`, `Dark`, `Light`), and `Window Backdrop` (`Mica`, `Acrylic`, `None`).
- **Power, Display, Smart Keys, Software Control, Updates, and Integrations:** Includes `Use Polkit (pkexec) for Linux Sysfs`, `Disable Lenovo Vantage / Hotkeys` service control, `Enable CLI`, and `Add CLI to PATH` (`~/.local/bin/lwt`).

---

## Linux Hardware & Sysfs Integration

| Feature | Linux Sysfs / Device Interface |
| :--- | :--- |
| **Device & BIOS Info** | `/sys/class/dmi/id/{sys_vendor,product_version,product_name,bios_version}` |
| **Power Mode** | `/sys/class/platform-profile/platform-profile-*/profile` or `/sys/firmware/acpi/platform_profile` |
| **Battery Telemetry** | `/sys/class/power_supply/BAT*` & `/sys/class/power_supply/ADP*` |
| **Conservation / Rapid Charge** | `legion_laptop` or `ideapad_acpi/VPC2004:00/{conservation_mode,rapidcharge}` |
| **Always-On USB / Fn Lock / WinKey / Touchpad / Camera / Overdrive / G-Sync** | `/sys/module/legion_laptop/drivers/platform:legion/...` & `/sys/bus/platform/drivers/ideapad_acpi/VPC2004:00/...` |
| **Custom Power Limits (PL1/PL2/cTGP)** | `legion_laptop/{cpu_shortterm_powerlimit,cpu_longterm_powerlimit,gpu_ctgp_powerlimit,...}` |
| **Maximum Fan Speed** | `legion_laptop/fan_fullspeed` (`1`/`0`) and `ideapad_acpi/VPC2004:00/fan_mode` (`133`/`0`) |
| **Fan RPM & 10-Point Fan Curve** | `/sys/class/hwmon/hwmon*` (`legion_hwmon`: `fan1_input`, `fan2_input`, `pwm1_auto_point*_temp`, `pwm*_auto_point*_pwm`) |
| **CPU / GPU / NVMe Temps & Power** | `/sys/class/hwmon/*` (`coretemp`, `k10temp`, `amdgpu`, `nvme`, `drivetemp`) & `/sys/class/powercap/intel-rapl:0/energy_uj` |
| **Y-Logo & I/O Port LEDs** | `/sys/class/leds/platform::ylogo/brightness` & `/sys/class/leds/platform::ioport/brightness` |
| **4-Zone RGB Keyboard** | `/dev/hidraw*` (`048D:*` / `17EF:*`) via `ioctl(HIDIOCSFEATURE)` |
| **Discrete GPU Suspend** | `/sys/bus/pci/devices/0000:01:00.0/power/{runtime_status,control}` |

---

## Architecture & Project Structure

```text
Lenovo-Workspace-Toolkit/
├── LenovoWorkspaceToolkit.sln
├── linux/Preview.sh                                      # Linux build + elevated (sudo/pkexec) launcher
├── windows\Preview.bat                                     # Windows build + launcher
├── LICENSE                                         # GNU General Public License v3.0
├── README.md
└── desktop/
    ├── LenovoWorkspaceToolkit.Core/                # Cross-platform Core library (.NET 8)
    │   ├── Models/
    │   │   └── HardwareModels.cs                   # PowerMode, BatteryMode, SensorSnapshot, FanCurvePoint, AppSettings
    │   └── Services/
    │       ├── ILegionHardwareService.cs           # Hardware abstraction interface
    │       ├── LinuxLegionHardwareService.cs       # Full LenovoLegionLinux + ACPI + hwmon + RAPL backend
    │       ├── HardwareServiceFactory.cs           # OS backend selector
    │       ├── RgbKeyboardService.cs               # Linux HIDIOCSFEATURE 4-Zone RGB controller
    │       ├── AutomationEngine.cs                 # Background AC/Battery automation pipeline runner
    │       ├── MacroEngine.cs                      # Numpad macro recorder & playback engine
    │       ├── DisplayAudioFeatureService.cs       # xrandr refresh rate, DPMS monitor off, pactl/amixer mic mute
    │       ├── SoftwareAndCliService.cs            # Service control & ~/.local/bin/lwt PATH installer
    │       ├── SystemIntegrationService.cs         # XDG Autostart (.desktop) & log viewer
    │       ├── SettingsService.cs                  # JSON configuration persistence
    │       └── WorkspaceLogger.cs                  # Thread-safe rolling file logger
    ├── LenovoWorkspaceToolkit.App/                 # Avalonia 11.2 Fluent Desktop Application
    │   ├── Animation/
    │   │   └── XimeAnimation.cs                    # XIME.Animation spring physics + SmoothScrollController
    │   ├── Controls/
    │   │   ├── CardControl.axaml(.cs)              # Fluent card row control
    │   │   └── FanCurveControl.axaml(.cs)          # Interactive 10-point draggable fan curve graph
    │   ├── Styles/
    │   │   └── WorkspaceTheme.axaml                # Dark & Light Fluent theme dictionaries
    │   ├── ViewModels/
    │   │   ├── MainWindowViewModel.cs
    │   │   └── PageViewModels.cs
    │   └── Views/
    │       ├── MainWindow.axaml(.cs)               # Extended titlebar, NavigationStore rail, XIME animations
    │       ├── DashboardPage.axaml(.cs)
    │       ├── BatteryPage.axaml(.cs)
    │       ├── KeyboardBacklightPage.axaml(.cs)
    │       ├── AutomationPage.axaml(.cs)
    │       ├── MacroPage.axaml(.cs)
    │       ├── PackagesPage.axaml(.cs)
    │       ├── SettingsPage.axaml(.cs)
    │       ├── DonatePage.axaml(.cs)
    │       ├── AboutPage.axaml(.cs)
    │       ├── DeviceInformationWindow.axaml(.cs)
    │       ├── GodModeWindow.axaml(.cs)
    │       └── OverclockWindow.axaml(.cs)
    └── LenovoWorkspaceToolkit.CLI/                 # Companion CLI (lwt)
        └── Program.cs
```

---

## Prerequisites

- **[.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (or newer, such as .NET 10 SDK)
- **Linux (recommended for full hardware control):**
  - Built-in `ideapad_acpi` and `platform_profile` kernel drivers (included in modern Linux kernels).
  - Optional but recommended: [**LenovoLegionLinux (`legion_laptop`)**](https://github.com/johnfanv2/LenovoLegionLinux) DKMS kernel module for full EC fan curves, custom power limits, overdrive, and hybrid mode.
  - Optional desktop utilities: `xrandr` (refresh rate), `xset` (turn off monitors), `pactl` or `amixer` (microphone mute), `xdotool` (macro playback).
- **Windows:** Windows 10 / 11 (x64).

---

## Quick Start & Building

### Linux (Development Preview with Root Access)
`Preview.sh` builds as your regular user and launches the compiled binary with elevated privileges (`sudo -E` in terminals, or `pkexec` non-interactively) so sysfs and `/dev/hidraw*` writes work immediately:
```bash
chmod +x Preview.sh
./linux/Preview.sh
```

### Windows
```bat
windows\Preview.bat
```

### Manual Build & Run
```bash
dotnet build LenovoWorkspaceToolkit.sln
dotnet run --project desktop/LenovoWorkspaceToolkit.App/LenovoWorkspaceToolkit.App.csproj
```

### Release Publish
```bash
dotnet publish desktop/LenovoWorkspaceToolkit.App/LenovoWorkspaceToolkit.App.csproj -c Release -o publish/app
dotnet publish desktop/LenovoWorkspaceToolkit.CLI/LenovoWorkspaceToolkit.CLI.csproj -c Release -o publish/cli
```

---

## Companion CLI (`lwt`)

Build and run the CLI directly (or enable **Settings → Integrations → Add CLI to PATH** to symlink `~/.local/bin/lwt`):

```bash
# Show detected device, BIOS, OS, and active sysfs backend
lwt info

# Print live CPU, GPU, Fan RPM, RAPL power, and NVMe disk temperatures
lwt sensors

# Get or set Power Mode (Quiet | Balance | Performance | Extreme | Custom)
lwt power get
sudo lwt power set Performance

# Get or set Battery Mode (Conservation | Normal | RapidCharge)
lwt battery get
sudo lwt battery set Conservation
```

---

## Configuration, Logs & Autostart

- **Settings JSON:** `~/.config/LenovoWorkspaceToolkit/settings.json` (Windows: `%AppData%\LenovoWorkspaceToolkit\settings.json`)
- **Diagnostic Logs:** `~/.config/LenovoWorkspaceToolkit/logs/workspace.log` (also accessible via the orange **Log** button in the titlebar)
- **Linux Autostart Entry:** `~/.config/autostart/lenovo-workspace-toolkit.desktop` (managed by **Settings → App Behavior → Autorun**)
- **CLI Symlink:** `~/.local/bin/lwt` (managed by **Settings → Integrations → Add CLI to PATH**)

---

## Troubleshooting

- **Sysfs / Fan / Power Mode writes fail with permission denied:** Launch via `./linux/Preview.sh` (runs with `sudo -E`) or configure udev/polkit rules for `/sys/module/legion_laptop` and `/sys/firmware/acpi/platform_profile`.
- **`legion_laptop` kernel module not detected:** The app automatically falls back to standard `ideapad_acpi` and `/sys/firmware/acpi/platform_profile`. To unlock full EC fan curves and custom wattage limits, install the `legion_laptop` DKMS module from [LenovoLegionLinux](https://github.com/johnfanv2/LenovoLegionLinux).
- **Keyboard RGB doesn't change:** Ensure you are running with root privileges or have a udev rule granting write access to `/dev/hidraw*` for Vendor ID `048d` (ITE Tech).

---

## Roadmap

- Native Windows WMI / NVAPI / DisplayConfig backend parity in `LenovoWorkspaceToolkit.Core`
- Per-key Spectrum RGB USB HID packet support (in addition to 4-Zone RGB)
- Wayland-native refresh rate & display power control (`wlr-randr` / KDE `kscreen-doctor` / GNOME DBus)
- Native system tray icon & OSD overlays (Fn+Q, Caps Lock, Refresh Rate)

---

## Credits & Acknowledgments

Lenovo Workspace Toolkit is built upon the work and generosity of the open-source community:

- [**LenovoLegionToolkit**](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit) by **Bartosz Cichecki** and the **LenovoLegionToolkit-Team** — Original Windows WPF UI/UX design, feature architecture, and hardware protocol references. Special thanks to **Metanome** for granting permission for this cross-platform port in [Discussion #513](https://github.com/orgs/LenovoLegionToolkit-Team/discussions/513).
- [**LenovoLegionLinux**](https://github.com/johnfanv2/LenovoLegionLinux) by **johnfanv2** and contributors — Linux `legion_laptop` kernel driver, sysfs/hwmon EC interfaces, and fan curve documentation.
- [**Avalonia UI**](https://github.com/AvaloniaUI/Avalonia) — Cross-platform .NET UI framework.
- [**FluentIcons.Avalonia**](https://github.com/davidxuang/FluentIcons) — Fluent System Icons for Avalonia.
- [**CommunityToolkit.Mvvm**](https://github.com/CommunityToolkit/dotnet) — Source-generated MVVM toolkit.
- **XIME.Animation** — Spring physics, motion curves, and smooth scroll architecture.

---

## License

This project is licensed under the **GNU General Public License v3.0 (GPL-3.0)**. See the [LICENSE](LICENSE) file for the full license text.
