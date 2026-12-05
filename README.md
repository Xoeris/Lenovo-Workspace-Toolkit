# Lenovo Workspace Toolkit

A control centre for Lenovo Legion and LOQ laptops on Linux, written in C# with .NET 8 and Avalonia 11.2. GPL-3.0.

The interface follows [LenovoLegionToolkit](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit), which
only runs on Windows. The hardware side talks to the Linux kernel: the `legion_laptop` driver from
[LenovoLegionLinux](https://github.com/johnfanv2/LenovoLegionLinux), `ideapad_acpi`, platform profiles, hwmon, power
supply, LEDs and the keyboard's USB HID.

Only Linux has a hardware backend so far. The app opens on Windows, but its controls do nothing there.

## What it does

**Dashboard.** Four live cards, refreshed every 2 seconds: CPU (model, load, clock, fan 1, temperature, package power
from RAPL), GPU (name, whether it is powered on, fan 2, temperature), motherboard and battery (PCH temperature, AC or
battery, charge) and RAM and disks (memory use, NVMe/SATA temperatures).

Below them are the controls:

- Power mode: Quiet, Balance, Performance, Extreme or Custom. Custom opens a window for CPU PL1/PL2 and GPU cTGP
  limits, maximum fan speed, fan controller lock and a 10-point fan curve you edit by dragging the points.
- Battery mode: Conservation (stops at 60%), Normal or Rapid Charge. Also overnight charging and always-on USB.
- GPU working mode (Hybrid, Hybrid iGPU only, Hybrid auto, dGPU only), a button to power down the discrete GPU, and
  GPU core and memory overclock offsets. The gear next to the discrete GPU opens Discrete GPU Management: the
  processes keeping it awake (with force kill), a Keep dGPU awake switch and the polling interval.
- Display refresh rate, panel overdrive, microphone mute (`pactl` or `amixer`) and turning the monitors off
  (`xset dpms force off`). Under [Voltrix](https://github.com/Xoeris/Voltrix) the refresh rate lists the panel's real
  rates and switches through the compositor; elsewhere it uses `xrandr`. Monitor off needs X11.
- Fn lock, Windows key lock, camera power, and the Y-logo and I/O port lights.

**Battery.** Charge, temperature, current, minimum and maximum discharge rate, current, full and design capacity, and
cycle count.

**Keyboard.** The white backlight level, or for 4-zone RGB keyboards, colours, brightness, speed, effects and six
profiles. RGB is sent straight to the keyboard over `/dev/hidraw` (ITE `048D:C984`, `048D:C982` and similar Lenovo
controllers). Per-key RGB is not supported yet.

**Actions.** Rules that run when the charger is plugged in or unplugged, or the battery runs low, and change the power
or battery mode. They are checked in order from top to bottom.

**Macros.** Record key sequences on the number pad keys, with options for repeating, ignoring delays and stopping when
another key is pressed. Playback uses `xdotool`.

**Settings.** Start with the desktop, minimise to tray or on close, always on top, compact mode, theme, and language
(English, Indonesian, Japanese, Simplified Chinese, German, Spanish). The CLI can be linked to `~/.local/bin/lwt` from
here, and writes can go through `pkexec` instead of running the whole app as root.

The titlebar shows the laptop model (click it for device and BIOS details) and has a button that opens the log.

## Where each feature reads and writes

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
| **Discrete GPU Management** | NVIDIA PCI device found by vendor `0x10de` (`power/{runtime_status,control}`), processes from `/proc/*/fd` → `/dev/nvidia*` |
| **Refresh Rate** | Voltrix: `$XDG_RUNTIME_DIR/voltrix/panel-rates` and `~/.config/voltrix/display.json`; otherwise `xrandr` |


## Requirements

- .NET 8 SDK or newer.
- A recent kernel. `ideapad_acpi` and platform profiles are built in, but fan curves, power limits, overdrive and
  hybrid mode need the `legion_laptop` module. A copy is included: `sudo linux/install-legion-module.sh` builds it,
  installs it and loads it at boot.
- Optional: `xrandr`, `xset`, `pactl` or `amixer`, `xdotool`.

## Building and running

Writing to sysfs and `/dev/hidraw` needs root. `linux/Preview.sh` builds as your user and then starts the app with
`sudo -E`, or `pkexec` when there is no terminal:

```bash
./linux/Preview.sh
```

Or build it yourself:

```bash
dotnet build LenovoWorkspaceToolkit.sln
dotnet run --project LenovoWorkspaceToolkit.Avalonia/LenovoWorkspaceToolkit.Avalonia.csproj

dotnet publish LenovoWorkspaceToolkit.Avalonia/LenovoWorkspaceToolkit.Avalonia.csproj -c Release -o publish/app
dotnet publish LenovoWorkspaceToolkit.CLI/LenovoWorkspaceToolkit.CLI.csproj -c Release -o publish/cli
```

## Command line

```bash
lwt info                          # model, BIOS, OS and which driver is in use
lwt sensors                       # temperatures, fans, power
lwt power get
sudo lwt power set Performance    # Quiet | Balance | Performance | Extreme | Custom
lwt battery get
sudo lwt battery set Conservation # Conservation | Normal | RapidCharge
sudo lwt fan 3                    # auto, 1 to 4, or max
```

## Project layout

- `LenovoWorkspaceToolkit.Avalonia`: the app (pages, windows, styles)
- `LenovoWorkspaceToolkit.Lib`: hardware services and models
- `LenovoWorkspaceToolkit.Lib.Automation` and `LenovoWorkspaceToolkit.Lib.Macro`: the Actions and Macros engines
- `LenovoWorkspaceToolkit.CLI`: the `lwt` command
- `linux/`, `macos/`, `windows/`: preview scripts; `linux/` also has the `legion_laptop` module and its installer

## Files

- Settings: `~/.config/LenovoWorkspaceToolkit/settings.json`
- Log: `~/.config/LenovoWorkspaceToolkit/logs/workspace.log`
- Autostart: `~/.config/autostart/lenovo-workspace-toolkit.desktop`

## Troubleshooting

- **Permission denied when changing modes or fans.** Start the app with `linux/Preview.sh`, turn on pkexec in
  Settings, or add udev/polkit rules for `/sys/module/legion_laptop` and `/sys/firmware/acpi/platform_profile`.
- **Fan curve and power limits are missing.** `legion_laptop` is not loaded; without it the app falls back to
  `ideapad_acpi` and the standard platform profile. Run `sudo linux/install-legion-module.sh`.
- **Keyboard colours don't change.** The app needs write access to `/dev/hidraw*` for vendor `048d`, either as root
  or through a udev rule.

## Planned

- A Windows hardware backend (WMI, NVAPI, DisplayConfig)
- Per-key RGB
- Refresh rate on Wayland compositors other than Voltrix, and monitor power on Wayland
- Tray icon and on-screen indicators for Fn+Q, Caps Lock and refresh rate changes

## Credits

- [**LenovoLegionToolkit**](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit) by **Bartosz Cichecki** and the **LenovoLegionToolkit-Team**: Original Windows WPF UI/UX design, feature architecture, and hardware protocol references. Special thanks to **Metanome** for granting permission for this cross-platform port in [Discussion #513](https://github.com/orgs/LenovoLegionToolkit-Team/discussions/513).
- [**LenovoLegionLinux**](https://github.com/johnfanv2/LenovoLegionLinux) by **johnfanv2** and contributors: Linux `legion_laptop` kernel driver, sysfs/hwmon EC interfaces, and fan curve documentation.
- [**Avalonia UI**](https://github.com/AvaloniaUI/Avalonia): Cross-platform .NET UI framework.
- [**FluentIcons.Avalonia**](https://github.com/davidxuang/FluentIcons): Fluent System Icons for Avalonia.
- [**CommunityToolkit.Mvvm**](https://github.com/CommunityToolkit/dotnet): Source-generated MVVM toolkit.
- **XIME.Animation**: the spring page transitions and smooth scrolling.

## License

GPL-3.0. See [LICENSE](LICENSE).
