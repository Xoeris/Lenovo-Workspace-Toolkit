# Lenovo Workspace Toolkit

**Lenovo Workspace Toolkit** is an open-source, cross-platform control center for Lenovo Legion and LOQ laptops, built with **C# (.NET 8)** and **Avalonia UI 11**.

It ports the Fluent UI design and workflow of [**LenovoLegionToolkit**](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit) from Windows WPF into cross-platform Avalonia, and integrates directly with [**LenovoLegionLinux**](https://github.com/johnfanv2/LenovoLegionLinux) (`legion_laptop` kernel module, `ideapad_acpi`, `platform-profile`, `hwmon`, `power_supply`, and `leds` sysfs interfaces) for native Linux hardware support.

---

## Features

- **Fluent Cross-Platform UI (Avalonia 11):**
  - Extended client-area titlebar with device model badge (`Device Information` modal), `Log` viewer button, and instant Dark / Light theme toggle.
  - Narrow vertical `NavigationStore` icon rail with active accent pill indicator and **XIME.Animation** spring page transitions + **XIME Smooth Scroll**.
  - Window Backdrop (`Mica`, `Acrylic`, `None`), Lock Window Size, Pin to Top, Compact Mode, and Minimize on Close.
- **Dashboard & Live Sensors (`SensorsControlV2`):**
  - 4-card real-time telemetry strip: **CPU** (model, utilization, clock, fan RPM, temperature, RAPL power), **GPU** (model, status, fan RPM, temperature), **Motherboard & Battery** (AC state, charge level), and **RAM & Disk** (memory usage, NVMe/SATA Disk 1 & Disk 2 temperatures).
  - **Power Mode:** `Quiet`, `Balance`, `Performance`, `Extreme`, and `Custom` (with dedicated **Custom Mode / GodMode** window for CPU PL1/PL2, GPU cTGP, Max Fan Speed, Lock Fan Controller, and 10-point EC Fan Curve table).
  - **Graphics & Display:** `GPU Working Mode` (`Hybrid`, `Hybrid-iGPU Only`, `Hybrid-Auto`, `dGPU Only`), `Discrete GPU` status & `Deactivate` runtime suspend, `Overclock GPU` dialog, `Refresh Rate` switcher (`xrandr`), `Overdrive`, `Microphone` mute, and `Turn Off Monitors` (DPMS).
  - **Hardware & Lighting:** `Battery Mode` (`Conservation`, `Normal`, `RapidCharge`), `Always on USB`, `Fn Lock`, `Disable Win Key`, `Camera Power`, `Panel Y-Logo` & `I/O Port` lights.
- **Battery Page:** Real-time charge percentage, AC/charging status, battery temperature, discharge rate (current/min/max), current/full/design capacity, and cycle count.
- **Keyboard Backlight:** Brightness & speed sliders, `1–6` profile tabs, visual Spectrum/LampArray RGB keyboard preview, Linux LED sysfs white backlight control, and 4-Zone RGB USB HID report builder (`/dev/hidraw*`).
- **Actions & Automation:** Background `AutomationEngine` monitoring AC adapter and battery transitions to run rule pipelines automatically.
- **Macros:** Numpad-bound macro recorder & playback engine (`MacroEngine`).
- **Companion CLI (`lwt`):**
  ```bash
  lwt info
  lwt sensors
  lwt power get | set <Quiet|Balance|Performance|Extreme|Custom>
  lwt battery get | set <Conservation|Normal|RapidCharge>
  ```

---

## Project Structure

```text
Lenovo-Workspace-Toolkit/
├── LenovoWorkspaceToolkit.sln
├── Preview.sh                          # Linux build & elevated preview launcher
├── Preview.bat                         # Windows build & preview launcher
├── LICENSE                             # GNU General Public License v3.0
└── desktop/
    ├── LenovoWorkspaceToolkit.Core/    # Models, LinuxLegionHardwareService, AutomationEngine, MacroEngine, RgbKeyboardService, Logger
    ├── LenovoWorkspaceToolkit.App/     # Avalonia 11 Fluent Desktop UI, XIME.Animation, Views & ViewModels
    └── LenovoWorkspaceToolkit.CLI/     # Command-line interface (lwt)
```

---

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer)
- **Linux (recommended for full EC features):**
  - [`legion_laptop`](https://github.com/johnfanv2/LenovoLegionLinux) kernel module (for full fan curves, custom power limits, overdrive, and hybrid mode) or built-in `ideapad_acpi` / `platform_profile`.
  - Root / `sudo` / `pkexec` privileges for writing to `/sys/module/legion_laptop` and `/sys/firmware/acpi/platform_profile`.

---

## Quick Start

### Linux
```bash
./Preview.sh
```

### Windows
```bat
Preview.bat
```

### Manual Build
```bash
dotnet build LenovoWorkspaceToolkit.sln
dotnet run --project desktop/LenovoWorkspaceToolkit.App/LenovoWorkspaceToolkit.App.csproj
```

---

## Credits & Acknowledgments

Lenovo Workspace Toolkit would not exist without the incredible open-source projects and maintainers below:

- [**LenovoLegionToolkit**](https://github.com/LenovoLegionToolkit-Team/LenovoLegionToolkit) by **Bartosz Cichecki** and the **LenovoLegionToolkit-Team** (including **Metanome** for granting permission for this cross-platform port in [Discussion #513](https://github.com/orgs/LenovoLegionToolkit-Team/discussions/513)) — Original WPF UI/UX design, feature architecture, and hardware protocol references.
- [**LenovoLegionLinux**](https://github.com/johnfanv2/LenovoLegionLinux) by **johnfanv2** and contributors — Linux `legion_laptop` kernel driver, sysfs/hwmon/EC interfaces, and fan curve documentation.
- [**Avalonia UI**](https://github.com/AvaloniaUI/Avalonia), [**FluentIcons.Avalonia**](https://github.com/davidxuang/FluentIcons), [**CommunityToolkit.Mvvm**](https://github.com/CommunityToolkit/dotnet), and **XIME.Animation**.

---

## License

This project is licensed under the **GNU General Public License v3.0 (GPL-3.0)** — see the [LICENSE](LICENSE) file for details.
