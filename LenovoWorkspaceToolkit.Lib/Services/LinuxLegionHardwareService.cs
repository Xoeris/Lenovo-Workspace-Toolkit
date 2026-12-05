using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using LenovoWorkspaceToolkit.Lib.Models;

namespace LenovoWorkspaceToolkit.Lib.Services;

/// <summary>
/// Cross-platform hardware service with full LenovoLegionLinux sysfs/hwmon/platform-profile support.
/// Maps directly to LenovoLegionLinux's legion_laptop kernel module, ideapad_acpi, platform_profile,
/// power_supply, hwmon, and LEDs sysfs interfaces.
/// </summary>
public class LinuxLegionHardwareService : ILegionHardwareService
{
    private const string LegionBasePrimary = "/sys/module/legion_laptop/drivers/platform:legion/legion";
    private const string LegionBaseFallback = "/sys/module/legion_laptop/drivers/platform:legion/PNP0C09:00";
    private const string IdeapadBase = "/sys/bus/platform/drivers/ideapad_acpi/VPC2004:00";
    private const string YLogoLedPath = "/sys/class/leds/platform::ylogo/brightness";
    private const string IoPortLedPath = "/sys/class/leds/platform::ioport/brightness";
    private const string NvidiaRuntimeStatusPath = "/sys/bus/pci/devices/0000:01:00.0/power/runtime_status";

    private readonly string _legionBase;
    private readonly bool _isLinux;
    private double _lastCpuTotal;
    private double _lastCpuIdle;
    private long _lastRaplUj;
    private DateTime _lastRaplTime = DateTime.MinValue;
    private readonly string _cachedCpuName;
    private readonly string _cachedGpuName;

    // Fallback in-memory state when running on non-Legion or read-only systems so UI stays responsive
    private PowerMode _fallbackPowerMode = PowerMode.Balance;
    private BatteryMode _fallbackBatteryMode = BatteryMode.Normal;
    private AlwaysOnUsbMode _fallbackAlwaysOnUsb = AlwaysOnUsbMode.Off;
    private HybridMode _fallbackHybridMode = HybridMode.On;
    private bool _fallbackOverdrive;
    private bool _fallbackGsync = true;
    private bool _fallbackFnLock;
    private bool _fallbackWinKeyDisabled;
    private bool _fallbackTouchpadLock;
    private bool _fallbackCameraPower = true;
    private bool _fallbackYLogo = true;
    private bool _fallbackIoPort;
    private WhiteKeyboardBacklightState _fallbackKbdBacklight = WhiteKeyboardBacklightState.Low;

    public LinuxLegionHardwareService()
    {
        _isLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
        _legionBase = Directory.Exists(LegionBasePrimary) ? LegionBasePrimary : LegionBaseFallback;
        _cachedCpuName = _isLinux ? DetectCpuModelName() : "Cross-Platform CPU";
        _cachedGpuName = _isLinux ? DetectGpuModelName() : "Cross-Platform GPU";
    }

    public DeviceInfo GetDeviceInfo()
    {
        if (!_isLinux)
        {
            return new DeviceInfo(
                "Lenovo",
                "Legion (Cross-Platform Mode)",
                "Unknown",
                RuntimeInformation.OSDescription,
                false,
                false,
                false,
                "N/A");
        }

        var vendor = ReadFirstLine("/sys/class/dmi/id/sys_vendor") ?? "Lenovo";
        var model = ReadFirstLine("/sys/class/dmi/id/product_version")
                    ?? ReadFirstLine("/sys/class/dmi/id/product_name")
                    ?? "Linux Workstation";
        var bios = ReadFirstLine("/sys/class/dmi/id/bios_version") ?? "Unknown";
        var legionLoaded = Directory.Exists(_legionBase);
        var ideapadLoaded = Directory.Exists(IdeapadBase);
        var hasRoot = Environment.IsPrivilegedProcess;

        return new DeviceInfo(
            vendor,
            model,
            bios,
            RuntimeInformation.OSDescription,
            legionLoaded,
            ideapadLoaded,
            hasRoot,
            legionLoaded ? _legionBase : (ideapadLoaded ? IdeapadBase : "Standard Linux Sysfs"),
            ReadFirstLine("/sys/class/dmi/id/product_name") ?? "",
            ReadFirstLine("/sys/class/dmi/id/bios_date") ?? "",
            ReadFirstLine("/sys/class/dmi/id/ec_firmware_release") ?? "",
            _cachedCpuName,
            _cachedGpuName,
            ReadMemTotalGb());
    }

    private static double ReadMemTotalGb()
    {
        try
        {
            var line = File.ReadLines("/proc/meminfo").FirstOrDefault(l => l.StartsWith("MemTotal:"));
            var kb = line?.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
            return double.TryParse(kb, out var v) ? v / 1024 / 1024 : 0;
        }
        catch { return 0; }
    }

    public Task<BatteryInformation> GetBatteryInformationAsync()
    {
        if (!_isLinux)
        {
            return Task.FromResult(new BatteryInformation(
                true, false, true, 84, 14.2, 15.8, 31.5, 76.4, 80.0, 42, "On AC Power", "2024-03", 95.5));
        }

        var batDir = FindPowerSupplyDir("Battery");
        var acDir = FindPowerSupplyDir("Mains");
        bool isAcConnected = acDir != null && ReadInt(Path.Combine(acDir, "online")) == 1;

        if (batDir == null)
        {
            return Task.FromResult(new BatteryInformation(
                false, false, isAcConnected, 100, 0, 0, 0, 0, 0, 0,
                isAcConnected ? "AC Power (No Battery Detected)" : "No Battery Detected",
                "Unknown", 100));
        }

        int percentage = ReadInt(Path.Combine(batDir, "capacity")) ?? 0;
        string status = ReadFirstLine(Path.Combine(batDir, "status")) ?? "Unknown";
        bool isCharging = status.Equals("Charging", StringComparison.OrdinalIgnoreCase);

        double voltageUv = ReadDouble(Path.Combine(batDir, "voltage_now")) ?? 0;
        double voltageV = voltageUv / 1_000_000.0;

        double powerUw = ReadDouble(Path.Combine(batDir, "power_now")) ?? 0;
        if (powerUw == 0)
        {
            double currentUa = ReadDouble(Path.Combine(batDir, "current_now")) ?? 0;
            powerUw = (currentUa / 1_000_000.0) * voltageV * 1_000_000.0;
        }
        double dischargeW = Math.Round(powerUw / 1_000_000.0, 2);

        double fullWh = (ReadDouble(Path.Combine(batDir, "energy_full")) ?? 0) / 1_000_000.0;
        double designWh = (ReadDouble(Path.Combine(batDir, "energy_full_design")) ?? 0) / 1_000_000.0;
        if (fullWh == 0 && voltageV > 0)
        {
            fullWh = ((ReadDouble(Path.Combine(batDir, "charge_full")) ?? 0) / 1_000_000.0) * voltageV;
            designWh = ((ReadDouble(Path.Combine(batDir, "charge_full_design")) ?? 0) / 1_000_000.0) * voltageV;
        }

        int cycles = ReadInt(Path.Combine(batDir, "cycle_count")) ?? 0;
        double tempRaw = ReadDouble(Path.Combine(batDir, "temp")) ?? 0;
        double tempC = tempRaw > 100 ? tempRaw / 10.0 : tempRaw;
        double health = designWh > 0 ? Math.Round((fullWh / designWh) * 100.0, 1) : 100.0;

        return Task.FromResult(new BatteryInformation(
            true,
            isCharging,
            isAcConnected,
            percentage,
            dischargeW,
            Math.Round(voltageV, 2),
            Math.Round(tempC, 1),
            Math.Round(fullWh, 2),
            Math.Round(designWh, 2),
            cycles,
            status,
            "Linux ACPI",
            Math.Min(100.0, health)));
    }

    public Task<SensorSnapshot> GetSensorsAsync()
    {
        if (!_isLinux)
        {
            return Task.FromResult(new SensorSnapshot(48, 42, 18, 9, 2100, 1900, 3200, 1450, false));
        }

        double cpuTemp = ReadHwmonTemp("coretemp", "k10temp", "zenpower", "legion_hwmon") ?? 0;
        double gpuTemp = ReadHwmonTemp("amdgpu", "nouveau", "nvidia") ?? 0;
        var (fan1, fan2) = ReadLegionFans();
        double cpuUsage = ReadLinuxCpuUsage();
        double cpuFreqMhz = ReadCpuFrequencyMhz();
        bool dgpuActive = (ReadFirstLine(NvidiaRuntimeStatusPath) ?? "").Equals("active", StringComparison.OrdinalIgnoreCase);
        var diskTemps = ReadDiskTemps();
        double cpuPowerW = ReadRaplCpuPowerWatts();

        return Task.FromResult(new SensorSnapshot(
            Math.Round(cpuTemp, 1),
            Math.Round(gpuTemp, 1),
            Math.Round(cpuUsage, 1),
            dgpuActive ? 15.0 : 0.0,
            fan1,
            fan2,
            Math.Round(cpuFreqMhz, 0),
            0,
            dgpuActive,
            _cachedCpuName,
            _cachedGpuName,
            diskTemps.Count > 0 ? Math.Round(diskTemps[0], 0) : 0,
            diskTemps.Count > 1 ? Math.Round(diskTemps[1], 0) : 0,
            Math.Round(cpuPowerW, 1)));
    }

    public Task<PowerMode> GetPowerModeAsync()
    {
        var profilePath = FindPlatformProfilePath();
        if (profilePath != null)
        {
            var val = (ReadFirstLine(profilePath) ?? "").Trim().ToLowerInvariant();
            return Task.FromResult(val switch
            {
                "quiet" or "low-power" => PowerMode.Quiet,
                "balanced" => PowerMode.Balance,
                "performance" => PowerMode.Performance,
                "balanced-performance" or "extreme" => PowerMode.Extreme,
                "custom" => PowerMode.Custom,
                _ => PowerMode.Balance
            });
        }
        return Task.FromResult(_fallbackPowerMode);
    }

    public Task<bool> SetPowerModeAsync(PowerMode mode)
    {
        _fallbackPowerMode = mode;
        var profilePath = FindPlatformProfilePath();
        if (profilePath == null) return Task.FromResult(true);

        var choicesPath = profilePath.EndsWith("/profile")
            ? profilePath[..^"/profile".Length] + "/choices"
            : "/sys/firmware/acpi/platform_profile_choices";
        var choices = (ReadFirstLine(choicesPath) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

        string value = mode switch
        {
            PowerMode.Quiet => choices.Contains("quiet") ? "quiet" : "low-power",
            PowerMode.Balance => "balanced",
            PowerMode.Performance => "performance",
            PowerMode.Extreme => choices.Contains("balanced-performance") ? "balanced-performance" : "performance",
            PowerMode.Custom => choices.Contains("custom") ? "custom" : "performance",
            _ => "balanced"
        };
        WorkspaceLogger.Info("PowerMode", $"Writing '{value}' (requested {mode}) to {profilePath}");
        return Task.FromResult(WriteSysfs(profilePath, value));
    }

    public Task<BatteryMode> GetBatteryModeAsync()
    {
        var conservationPath = ResolveFeaturePath("conservation_mode");
        var rapidPath = ResolveFeaturePath("rapidcharge");

        if (conservationPath != null && ReadInt(conservationPath) == 1)
            return Task.FromResult(BatteryMode.Conservation);
        if (rapidPath != null && ReadInt(rapidPath) == 1)
            return Task.FromResult(BatteryMode.RapidCharge);

        return Task.FromResult(conservationPath != null || rapidPath != null ? BatteryMode.Normal : _fallbackBatteryMode);
    }

    public Task<bool> SetBatteryModeAsync(BatteryMode mode)
    {
        _fallbackBatteryMode = mode;
        var conservationPath = ResolveFeaturePath("conservation_mode");
        var rapidPath = ResolveFeaturePath("rapidcharge");
        if (conservationPath == null && rapidPath == null) return Task.FromResult(true);

        bool ok = true;
        if (conservationPath != null)
            ok &= WriteSysfs(conservationPath, mode == BatteryMode.Conservation ? "1" : "0");
        if (rapidPath != null)
            ok &= WriteSysfs(rapidPath, mode == BatteryMode.RapidCharge ? "1" : "0");
        return Task.FromResult(ok);
    }

    public Task<AlwaysOnUsbMode> GetAlwaysOnUsbAsync()
    {
        var path = ResolveFeaturePath("usb_charging");
        if (path != null)
        {
            var val = ReadInt(path) ?? 0;
            return Task.FromResult(val == 1 ? AlwaysOnUsbMode.OnAlways : AlwaysOnUsbMode.Off);
        }
        return Task.FromResult(_fallbackAlwaysOnUsb);
    }

    public Task<bool> SetAlwaysOnUsbAsync(AlwaysOnUsbMode mode)
    {
        _fallbackAlwaysOnUsb = mode;
        var path = ResolveFeaturePath("usb_charging");
        if (path == null) return Task.FromResult(true);
        return Task.FromResult(WriteSysfs(path, mode == AlwaysOnUsbMode.Off ? "0" : "1"));
    }

    public Task<bool> GetOverdriveAsync() => ReadBoolFeature("overdrive", _fallbackOverdrive);
    public Task<bool> SetOverdriveAsync(bool enabled) { _fallbackOverdrive = enabled; return WriteBoolFeature("overdrive", enabled); }

    public Task<bool> GetGsyncHybridAsync() => ReadBoolFeature("gsync", _fallbackGsync);
    public Task<bool> SetGsyncHybridAsync(bool enabled) { _fallbackGsync = enabled; return WriteBoolFeature("gsync", enabled); }

    public async Task<HybridMode> GetHybridModeAsync()
    {
        var gsync = await GetGsyncHybridAsync();
        if (!gsync) return HybridMode.Off;
        return _fallbackHybridMode == HybridMode.Off ? HybridMode.On : _fallbackHybridMode;
    }

    public Task<bool> SetHybridModeAsync(HybridMode mode)
    {
        _fallbackHybridMode = mode;
        bool enableHybrid = mode != HybridMode.Off;
        _fallbackGsync = enableHybrid;
        WorkspaceLogger.Info("Graphics", $"Setting GPU Working Mode to {mode} (gsync={enableHybrid})");
        return WriteBoolFeature("gsync", enableHybrid);
    }

    public Task<bool> DeactivateDiscreteGpuAsync()
    {
        const string controlPath = "/sys/bus/pci/devices/0000:01:00.0/power/control";
        if (File.Exists(controlPath))
        {
            WorkspaceLogger.Info("Graphics", "Requesting dGPU runtime suspend via PCI power/control=auto.");
            return Task.FromResult(WriteSysfs(controlPath, "auto"));
        }
        WorkspaceLogger.Warn("Graphics", "Discrete GPU PCI device 0000:01:00.0 not found.");
        return Task.FromResult(false);
    }

    public Task<bool> GetFnLockAsync() => ReadBoolFeature("fn_lock", _fallbackFnLock);
    public Task<bool> SetFnLockAsync(bool enabled) { _fallbackFnLock = enabled; return WriteBoolFeature("fn_lock", enabled); }

    public Task<bool> GetWinKeyDisabledAsync() => ReadBoolFeature("winkey", _fallbackWinKeyDisabled);
    public Task<bool> SetWinKeyDisabledAsync(bool disabled) { _fallbackWinKeyDisabled = disabled; return WriteBoolFeature("winkey", disabled); }

    public Task<bool> GetTouchpadLockAsync() => ReadBoolFeature("touchpad", _fallbackTouchpadLock);
    public Task<bool> SetTouchpadLockAsync(bool locked) { _fallbackTouchpadLock = locked; return WriteBoolFeature("touchpad", locked); }

    public Task<bool> GetCameraPowerAsync() => ReadBoolFeature("camera_power", _fallbackCameraPower);
    public Task<bool> SetCameraPowerAsync(bool enabled) { _fallbackCameraPower = enabled; return WriteBoolFeature("camera_power", enabled); }

    public Task<bool> GetYLogoLightAsync()
    {
        if (File.Exists(YLogoLedPath)) return Task.FromResult((ReadInt(YLogoLedPath) ?? 0) > 0);
        return Task.FromResult(_fallbackYLogo);
    }

    public Task<bool> SetYLogoLightAsync(bool enabled)
    {
        _fallbackYLogo = enabled;
        return Task.FromResult(!File.Exists(YLogoLedPath) || WriteSysfs(YLogoLedPath, enabled ? "1" : "0"));
    }

    public Task<bool> GetIoPortLightAsync()
    {
        if (File.Exists(IoPortLedPath)) return Task.FromResult((ReadInt(IoPortLedPath) ?? 0) > 0);
        return Task.FromResult(_fallbackIoPort);
    }

    public Task<bool> SetIoPortLightAsync(bool enabled)
    {
        _fallbackIoPort = enabled;
        return Task.FromResult(!File.Exists(IoPortLedPath) || WriteSysfs(IoPortLedPath, enabled ? "1" : "0"));
    }

    public Task<WhiteKeyboardBacklightState> GetWhiteKeyboardBacklightAsync()
    {
        var kbdPath = FindKeyboardBacklightPath();
        if (kbdPath != null)
        {
            var val = ReadInt(kbdPath) ?? 0;
            return Task.FromResult((WhiteKeyboardBacklightState)Math.Clamp(val, 0, 2));
        }
        return Task.FromResult(_fallbackKbdBacklight);
    }

    public Task<bool> SetWhiteKeyboardBacklightAsync(WhiteKeyboardBacklightState state)
    {
        _fallbackKbdBacklight = state;
        var kbdPath = FindKeyboardBacklightPath();
        if (kbdPath == null) return Task.FromResult(true);
        return Task.FromResult(WriteSysfs(kbdPath, ((int)state).ToString()));
    }

    public Task<List<FanCurvePoint>> GetFanCurveAsync()
    {
        var points = new List<FanCurvePoint>();
        var hwmonDir = FindLegionHwmonDir();
        bool isLevelMode = string.Equals(ReadFirstLine(Path.Combine(_legionBase, "fancurve_speed_unit")), "level", StringComparison.OrdinalIgnoreCase);
        var rpmTable = ReadLevelRpmTable();

        if (hwmonDir != null)
        {
            for (int i = 1; i <= 10; i++)
            {
                int temp = ReadInt(Path.Combine(hwmonDir, $"pwm1_auto_point{i}_temp")) ?? (35 + i * 6);
                int raw1 = ReadInt(Path.Combine(hwmonDir, $"pwm1_auto_point{i}_pwm")) ?? (i * 25);
                int raw2 = ReadInt(Path.Combine(hwmonDir, $"pwm2_auto_point{i}_pwm")) ?? raw1;
                int rpm1 = (int)Math.Round((Math.Clamp(raw1, 0, 255) / 255.0) * 5000.0);
                int rpm2 = (int)Math.Round((Math.Clamp(raw2, 0, 255) / 255.0) * 5000.0);
                points.Add(new FanCurvePoint(i, temp, rpm1, rpm2));
            }
            return Task.FromResult(points);
        }

        for (int i = 1; i <= 10; i++)
            points.Add(new FanCurvePoint(i, 35 + i * 6, LevelToRpm(i, rpmTable), LevelToRpm(i, rpmTable)));
        return Task.FromResult(points);
    }

    public Task<bool> SetFanCurveAsync(List<FanCurvePoint> points)
    {
        var hwmonDir = FindLegionHwmonDir();
        if (hwmonDir == null) return Task.FromResult(true);

        bool isLevelMode = string.Equals(ReadFirstLine(Path.Combine(_legionBase, "fancurve_speed_unit")), "level", StringComparison.OrdinalIgnoreCase);
        var rpmTable = ReadLevelRpmTable();

        bool ok = true;
        foreach (var pt in points)
        {
            int pwm1 = (int)Math.Round(Math.Clamp(pt.Fan1SpeedRpm / 5000.0, 0.12, 1.0) * 255.0);
            int pwm2 = (int)Math.Round(Math.Clamp(pt.Fan2SpeedRpm / 5000.0, 0.12, 1.0) * 255.0);
            ok &= WriteIfExists(Path.Combine(hwmonDir, $"pwm1_auto_point{pt.PointIndex}_pwm"), pwm1.ToString());
            ok &= WriteIfExists(Path.Combine(hwmonDir, $"pwm2_auto_point{pt.PointIndex}_pwm"), pwm2.ToString());
        }
        return Task.FromResult(ok);
    }

    public Task<CustomPowerLimits> GetCustomPowerLimitsAsync()
    {
        bool maxFan = ReadInt(Path.Combine(_legionBase, "fan_maxspeed")) == 1
                      || ReadInt(Path.Combine(_legionBase, "fan_fullspeed")) == 1
                      || ReadInt(Path.Combine(IdeapadBase, "fan_mode")) == 2;
        return Task.FromResult(new CustomPowerLimits(
            ReadInt(Path.Combine(_legionBase, "cpu_shortterm_powerlimit")) ?? 80,
            ReadInt(Path.Combine(_legionBase, "cpu_longterm_powerlimit")) ?? 55,
            ReadInt(Path.Combine(_legionBase, "cpu_peak_powerlimit")) ?? 100,
            ReadInt(Path.Combine(_legionBase, "gpu_ctgp_powerlimit")) ?? 115,
            ReadInt(Path.Combine(_legionBase, "gpu_ppab_powerlimit")) ?? 25,
            ReadInt(Path.Combine(_legionBase, "gpu_temperature_limit")) ?? 87,
            maxFan,
            ReadInt(Path.Combine(_legionBase, "lockfancontroller")) == 1));
    }

    public Task<bool> SetCustomPowerLimitsAsync(CustomPowerLimits limits)
    {
        bool ok = true;
        if (Directory.Exists(_legionBase))
        {
            ok &= WriteIfExists(Path.Combine(_legionBase, "cpu_shortterm_powerlimit"), limits.CpuShortTermWatts.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "cpu_longterm_powerlimit"), limits.CpuLongTermWatts.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "cpu_peak_powerlimit"), limits.CpuPeakWatts.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "gpu_ctgp_powerlimit"), limits.GpuCtgpWatts.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "gpu_ppab_powerlimit"), limits.GpuPpabWatts.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "gpu_temperature_limit"), limits.GpuTempLimitC.ToString());
            ok &= WriteIfExists(Path.Combine(_legionBase, "fan_maxspeed"), limits.MaxFanSpeed ? "1" : "0");
            ok &= WriteIfExists(Path.Combine(_legionBase, "fan_fullspeed"), limits.MaxFanSpeed ? "1" : "0");
            ok &= WriteIfExists(Path.Combine(_legionBase, "lockfancontroller"), limits.LockFanController ? "1" : "0");

            // On level-based Legion Slim 5 / LOQ ECs where fan_maxspeed/fan_fullspeed read back 0,
            // force all 10 fan curve points to max level (10 = 5000 RPM) or restore balanced ladder (1..10).
            var hwmonDir = FindLegionHwmonDir();
            if (hwmonDir != null)
            {
                for (int i = 1; i <= 10; i++)
                {
                    int pwm = limits.MaxFanSpeed ? 255 : Math.Clamp(i * 25, 30, 255);
                    WriteIfExists(Path.Combine(hwmonDir, $"pwm1_auto_point{i}_pwm"), pwm.ToString());
                    WriteIfExists(Path.Combine(hwmonDir, $"pwm2_auto_point{i}_pwm"), pwm.ToString());
                }
            }
        }

        // ideapad_acpi fan_mode: 2 = Dust Cleaning / Maximum Fan Speed, 0 = Auto/Standard
        var ideapadFanMode = Path.Combine(IdeapadBase, "fan_mode");
        if (File.Exists(ideapadFanMode))
        {
            ok &= WriteSysfs(ideapadFanMode, limits.MaxFanSpeed ? "2" : "0");
        }
        return Task.FromResult(ok);
    }

    public Task<bool> SetMaxFanSpeedAsync(bool enabled)
    {
        return Task.Run(() =>
        {
            bool ok = true;

            if (Directory.Exists(_legionBase))
            {
                ok &= WriteIfExists(Path.Combine(_legionBase, "fan_maxspeed"), enabled ? "1" : "0");
                ok &= WriteIfExists(Path.Combine(_legionBase, "fan_fullspeed"), enabled ? "1" : "0");

                var hwmonDir = FindLegionHwmonDir();
                if (hwmonDir != null)
                {
                    // Double-commit PWM table (~150ms apart) so the Legion EC immediately reloads
                    // and jumps to 5000 RPM / normal without waiting for a second Apply press.
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int i = 1; i <= 10; i++)
                        {
                            int pwm = enabled ? 255 : Math.Clamp(i * 25, 30, 255);
                            WriteIfExists(Path.Combine(hwmonDir, $"pwm1_auto_point{i}_pwm"), pwm.ToString());
                            WriteIfExists(Path.Combine(hwmonDir, $"pwm2_auto_point{i}_pwm"), pwm.ToString());
                        }
                        if (pass == 0) Thread.Sleep(150);
                    }
                }
            }

            // IMPORTANT: Write ideapad_acpi fan_mode LAST (after pwm1_auto_point*) so the EC triggers
            // instant 5000 RPM (2) or instant normal (0) without pwm writes resetting it to slow ramp.
            var ideapadFanMode = Path.Combine(IdeapadBase, "fan_mode");
            if (File.Exists(ideapadFanMode))
            {
                ok &= WriteSysfs(ideapadFanMode, enabled ? "2" : "0");
            }

            return ok;
        });
    }

    public Task<bool> SetFanSpeedTierAsync(int targetPwm)
    {
        bool isMax = targetPwm >= 255;
        bool isAuto = targetPwm < 0;

        return Task.Run(() =>
        {
            bool ok = true;
            var hwmonDir = FindLegionHwmonDir();
            var ideapadFanMode = Path.Combine(IdeapadBase, "fan_mode");

            void WritePwmPoints()
            {
                if (hwmonDir == null) return;
                for (int i = 1; i <= 10; i++)
                {
                    int pwm = isAuto ? Math.Clamp(i * 25, 30, 255) : Math.Clamp(targetPwm, 25, 255);
                    WriteIfExists(Path.Combine(hwmonDir, $"pwm1_auto_point{i}_pwm"), pwm.ToString());
                    WriteIfExists(Path.Combine(hwmonDir, $"pwm2_auto_point{i}_pwm"), pwm.ToString());
                }
            }

            if (Directory.Exists(_legionBase))
            {
                ok &= WriteIfExists(Path.Combine(_legionBase, "fan_maxspeed"), isMax ? "1" : "0");
                ok &= WriteIfExists(Path.Combine(_legionBase, "fan_fullspeed"), isMax ? "1" : "0");
                WritePwmPoints();
                Thread.Sleep(150);
                WritePwmPoints();
            }
            if (File.Exists(ideapadFanMode))
                ok &= WriteSysfs(ideapadFanMode, isMax ? "2" : "0");

            // Pass 2 (250ms later): full EC commit so target tier applies immediately
            Thread.Sleep(250);
            if (Directory.Exists(_legionBase))
            {
                foreach (var attr in new[] { "cpu_shortterm_powerlimit", "cpu_longterm_powerlimit", "cpu_peak_powerlimit", "gpu_ctgp_powerlimit", "gpu_ppab_powerlimit", "gpu_temperature_limit" })
                {
                    var p = Path.Combine(_legionBase, attr);
                    var cur = ReadFirstLine(p);
                    if (cur != null) WriteIfExists(p, cur);
                }
                ok &= WriteIfExists(Path.Combine(_legionBase, "lockfancontroller"), "0");
                WritePwmPoints();
            }
            if (File.Exists(ideapadFanMode))
                ok &= WriteSysfs(ideapadFanMode, isMax ? "2" : "0");

            return ok;
        });
    }

    public Task<List<DriverPackageInfo>> GetLinuxModulePackagesAsync()
    {
        bool legionLoaded = Directory.Exists(_legionBase);
        bool ideapadLoaded = Directory.Exists(IdeapadBase);
        bool platformProfile = FindPlatformProfilePath() != null;
        bool kbdLed = FindKeyboardBacklightPath() != null;

        var list = new List<DriverPackageInfo>
        {
            new("legion_laptop (LenovoLegionLinux)", "Kernel Module", legionLoaded ? "Loaded" : "Not Loaded",
                legionLoaded ? "Active" : "Optional / Install DKMS",
                "Provides full EC fan curve control, custom power limits, overdrive, hybrid mode, and mini-fan curves."),
            new("ideapad_acpi", "Linux Kernel Built-in", ideapadLoaded ? "Loaded" : "Not Detected",
                ideapadLoaded ? "Active" : "Unavailable",
                "Standard Lenovo ACPI driver for conservation mode, Fn Lock, USB charging, and camera power."),
            new("ACPI Platform Profile", "Linux Thermal", platformProfile ? "Available" : "Unavailable",
                platformProfile ? "Active" : "Fallback",
                "Controls Quiet, Balanced, Performance, and Custom thermal profiles via /sys/class/platform-profile."),
            new("Keyboard Backlight LED Class", "Input / Lighting", kbdLed ? "Detected" : "Not Detected",
                kbdLed ? "Active" : "Unavailable",
                "Controls white/RGB keyboard backlight brightness via /sys/class/leds.")
        };
        return Task.FromResult(list);
    }

    // --- Helpers ---

    private Task<bool> ReadBoolFeature(string name, bool fallback)
    {
        var path = ResolveFeaturePath(name);
        if (path != null)
            return Task.FromResult((ReadInt(path) ?? 0) == 1);
        return Task.FromResult(fallback);
    }

    private Task<bool> WriteBoolFeature(string name, bool value)
    {
        var path = ResolveFeaturePath(name);
        if (path == null) return Task.FromResult(true);
        return Task.FromResult(WriteSysfs(path, value ? "1" : "0"));
    }

    private string? ResolveFeaturePath(string featureName)
    {
        var p1 = Path.Combine(_legionBase, featureName);
        if (File.Exists(p1)) return p1;
        var p2 = Path.Combine(IdeapadBase, featureName);
        if (File.Exists(p2)) return p2;
        return null;
    }

    private static string? FindPlatformProfilePath()
    {
        if (Directory.Exists("/sys/class/platform-profile"))
        {
            foreach (var dir in Directory.GetDirectories("/sys/class/platform-profile"))
            {
                var p = Path.Combine(dir, "profile");
                if (File.Exists(p)) return p;
            }
        }
        return File.Exists("/sys/firmware/acpi/platform_profile") ? "/sys/firmware/acpi/platform_profile" : null;
    }

    private static string? FindPowerSupplyDir(string targetType)
    {
        if (!Directory.Exists("/sys/class/power_supply")) return null;
        foreach (var dir in Directory.GetDirectories("/sys/class/power_supply"))
        {
            var type = ReadFirstLine(Path.Combine(dir, "type"));
            if (string.Equals(type, targetType, StringComparison.OrdinalIgnoreCase))
                return dir;
        }
        return null;
    }

    private static string? FindKeyboardBacklightPath()
    {
        if (!Directory.Exists("/sys/class/leds")) return null;
        foreach (var dir in Directory.GetDirectories("/sys/class/leds"))
        {
            if (dir.Contains("kbd_backlight", StringComparison.OrdinalIgnoreCase))
            {
                var b = Path.Combine(dir, "brightness");
                if (File.Exists(b)) return b;
            }
        }
        return null;
    }

    private int[] ReadLevelRpmTable()
    {
        var line = ReadFirstLine(Path.Combine(_legionBase, "fan1_level_rpm_table"));
        if (!string.IsNullOrWhiteSpace(line))
        {
            var parsed = line.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var v) ? v : 0).ToArray();
            if (parsed.Length >= 10) return parsed;
        }
        return new[] { 0, 1700, 1900, 2100, 2400, 2900, 3200, 3500, 3800, 5000 };
    }

    private static int LevelToRpm(int level, int[] table)
    {
        int idx = Math.Clamp(level - 1, 0, table.Length - 1);
        return table[idx];
    }

    private static int RpmToLevel(int rpm, int[] table)
    {
        int bestIdx = 0;
        int bestDiff = int.MaxValue;
        for (int i = 0; i < table.Length; i++)
        {
            int diff = Math.Abs(table[i] - rpm);
            if (diff < bestDiff) { bestDiff = diff; bestIdx = i; }
        }
        return bestIdx + 1;
    }

    private string? FindLegionHwmonDir()
    {
        // Always prefer legion_laptop's own hwmon directory (contains pwm1_auto_point* & fan*_input)
        var directHwmon = Path.Combine(_legionBase, "hwmon");
        if (Directory.Exists(directHwmon))
        {
            var first = Directory.GetDirectories(directHwmon).FirstOrDefault();
            if (first != null) return first;
        }

        if (!Directory.Exists("/sys/class/hwmon")) return null;
        string? fallbackWmi = null;
        foreach (var dir in Directory.GetDirectories("/sys/class/hwmon"))
        {
            var name = ReadFirstLine(Path.Combine(dir, "name"));
            if (name == null) continue;
            if (name.Contains("legion", StringComparison.OrdinalIgnoreCase))
                return dir;
            if (name.Contains("lenovo_wmi", StringComparison.OrdinalIgnoreCase))
                fallbackWmi = dir;
        }
        return fallbackWmi;
    }

    private (int fan1, int fan2) ReadLegionFans()
    {
        var hwmon = FindLegionHwmonDir();
        if (hwmon == null) return (0, 0);
        return (ReadInt(Path.Combine(hwmon, "fan1_input")) ?? 0,
                ReadInt(Path.Combine(hwmon, "fan2_input")) ?? 0);
    }

    private static double? ReadHwmonTemp(params string[] driverNames)
    {
        if (!Directory.Exists("/sys/class/hwmon")) return null;
        foreach (var dir in Directory.GetDirectories("/sys/class/hwmon"))
        {
            var name = ReadFirstLine(Path.Combine(dir, "name")) ?? "";
            if (driverNames.Any(d => name.Contains(d, StringComparison.OrdinalIgnoreCase)))
            {
                var raw = ReadDouble(Path.Combine(dir, "temp1_input"));
                if (raw.HasValue) return raw.Value > 1000 ? raw.Value / 1000.0 : raw.Value;
            }
        }
        return null;
    }

    private double ReadLinuxCpuUsage()
    {
        try
        {
            var line = ReadFirstLine("/proc/stat");
            if (line == null || !line.StartsWith("cpu ")) return 0;
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 5) return 0;

            double total = 0;
            for (int i = 1; i < parts.Length; i++)
                if (double.TryParse(parts[i], out var v)) total += v;
            double idle = double.TryParse(parts[4], out var id) ? id : 0;

            double diffTotal = total - _lastCpuTotal;
            double diffIdle = idle - _lastCpuIdle;
            _lastCpuTotal = total;
            _lastCpuIdle = idle;

            return diffTotal > 0 ? Math.Clamp((1.0 - diffIdle / diffTotal) * 100.0, 0, 100) : 0;
        }
        catch { return 0; }
    }

    private static double ReadCpuFrequencyMhz()
    {
        var khz = ReadDouble("/sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq");
        return khz.HasValue ? khz.Value / 1000.0 : 0;
    }

    private static string DetectCpuModelName()
    {
        try
        {
            if (File.Exists("/proc/cpuinfo"))
            {
                var line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name"));
                if (line != null)
                {
                    var idx = line.IndexOf(':');
                    if (idx >= 0) return line[(idx + 1)..].Trim().Replace("(R)", "").Replace("(TM)", "");
                }
            }
        }
        catch { }
        return "Linux CPU";
    }

    private static string DetectGpuModelName()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = "lspci",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            });
            var output = p?.StandardOutput.ReadToEnd() ?? "";
            p?.WaitForExit(1000);
            foreach (var line in output.Split('\n'))
            {
                if (line.Contains("VGA compatible controller", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("3D controller", StringComparison.OrdinalIgnoreCase))
                {
                    if (line.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || line.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                    {
                        var idx = line.IndexOf(": ", StringComparison.Ordinal);
                        if (idx >= 0) return line[(idx + 2)..].Trim();
                    }
                }
            }
        }
        catch { }
        return "Discrete GPU";
    }

    private static List<double> ReadDiskTemps()
    {
        var temps = new List<double>();
        if (!Directory.Exists("/sys/class/hwmon")) return temps;
        foreach (var dir in Directory.GetDirectories("/sys/class/hwmon"))
        {
            var name = ReadFirstLine(Path.Combine(dir, "name")) ?? "";
            if (name.Contains("nvme", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("drivetemp", StringComparison.OrdinalIgnoreCase))
            {
                var raw = ReadDouble(Path.Combine(dir, "temp1_input"));
                if (raw.HasValue) temps.Add(raw.Value > 1000 ? raw.Value / 1000.0 : raw.Value);
            }
        }
        return temps;
    }

    private double ReadRaplCpuPowerWatts()
    {
        const string raplPath = "/sys/class/powercap/intel-rapl:0/energy_uj";
        var s = ReadFirstLine(raplPath);
        if (s == null || !long.TryParse(s, out var currentUj)) return 0;

        var now = DateTime.UtcNow;
        double watts = 0;
        if (_lastRaplTime != DateTime.MinValue && currentUj >= _lastRaplUj)
        {
            var dt = (now - _lastRaplTime).TotalSeconds;
            if (dt > 0.1) watts = (currentUj - _lastRaplUj) / 1_000_000.0 / dt;
        }
        _lastRaplUj = currentUj;
        _lastRaplTime = now;
        return watts;
    }

    private static string? ReadFirstLine(string path)
    {
        try { return File.Exists(path) ? File.ReadLines(path).FirstOrDefault()?.Trim() : null; }
        catch { return null; }
    }

    private static int? ReadInt(string path)
    {
        var s = ReadFirstLine(path);
        return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    private static double? ReadDouble(string path)
    {
        var s = ReadFirstLine(path);
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    private static bool WriteIfExists(string path, string value)
        => !File.Exists(path) || WriteSysfs(path, value);

    private static bool WriteSysfs(string path, string value)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            File.WriteAllText(path, value);
            sw.Stop();
            WorkspaceLogger.LogSysfsWrite(path, value, true, ReadFirstLine(path), sw.ElapsedMilliseconds);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            try
            {
                using var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = "pkexec",
                    ArgumentList = { "tee", path },
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                if (proc == null) return false;
                proc.StandardInput.Write(value);
                proc.StandardInput.Close();
                proc.WaitForExit(3000);
                sw.Stop();
                bool ok = proc.ExitCode == 0;
                WorkspaceLogger.LogSysfsWrite(path, value, ok, ReadFirstLine(path), sw.ElapsedMilliseconds);
                return ok;
            }
            catch (Exception ex)
            {
                sw.Stop();
                WorkspaceLogger.Error("SYSFS", $"pkexec write failed for {path}", ex);
                return false;
            }
        }
        catch (Exception ex)
        {
            sw.Stop();
            WorkspaceLogger.LogSysfsWrite(path, value, false, ex.Message, sw.ElapsedMilliseconds);
            return false;
        }
    }
}
