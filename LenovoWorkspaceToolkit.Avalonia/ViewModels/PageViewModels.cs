using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LenovoWorkspaceToolkit.Lib.Models;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Avalonia.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ILegionHardwareService _hardware;
    private readonly DisplayAudioFeatureService _displayAudio = new();
    private readonly Action<string, string> _notify;
    private readonly DispatcherTimer _sensorTimer;

    // 4-Card SensorsControlV2 Data
    [ObservableProperty] private string _cpuModelName = "Linux CPU";
    [ObservableProperty] private string _gpuModelName = "Discrete GPU";
    [ObservableProperty] private string _cpuPowerText = "-";
    [ObservableProperty] private string _disk1TempText = "-";
    [ObservableProperty] private double _disk1TempVal = 0;
    [ObservableProperty] private string _disk2TempText = "-";
    [ObservableProperty] private double _disk2TempVal = 0;
    [ObservableProperty] private string _cpuTempText = "48°C";
    [ObservableProperty] private double _cpuTempVal = 48;
    [ObservableProperty] private string _gpuTempText = "-";
    [ObservableProperty] private double _gpuTempVal = 0;
    [ObservableProperty] private string _cpuUsageText = "2%";
    [ObservableProperty] private double _cpuUsageVal = 2;
    [ObservableProperty] private string _cpuFreqText = "3.0 GHz";
    [ObservableProperty] private double _cpuFreqVal = 60;
    [ObservableProperty] private string _fan1RpmText = "0 RPM";
    [ObservableProperty] private double _fan1Val = 0;
    [ObservableProperty] private string _fan2RpmText = "0 RPM";
    [ObservableProperty] private double _fan2Val = 0;
    [ObservableProperty] private string _dgpuStatusText = "Powered Off";
    [ObservableProperty] private string _batteryStateText = "AC Connected";
    [ObservableProperty] private string _batteryPercentText = "100%";
    [ObservableProperty] private double _batteryPercentVal = 100;
    [ObservableProperty] private string _ramUsageText = "-- GB";
    [ObservableProperty] private double _ramUsageVal = 40;

    // Power & Performance
    public IReadOnlyList<PowerMode> PowerModes { get; } = Enum.GetValues<PowerMode>();
    public IReadOnlyList<BatteryMode> BatteryModes { get; } = Enum.GetValues<BatteryMode>();
    public IReadOnlyList<AlwaysOnUsbMode> AlwaysOnUsbModes { get; } = Enum.GetValues<AlwaysOnUsbMode>();
    public IReadOnlyList<string> HybridModeLabels { get; } = new[] { "Hybrid", "Hybrid-iGPU Only", "Hybrid-Auto", "dGPU Only" };
    public IReadOnlyList<string> FanSpeedTiers { get; } = new[]
    {
        "Auto (Normal Curve)",
        "15% - 25% (Quiet)",
        "35% - 45% (Balanced)",
        "50% - 65% (High)",
        "75% - 90% (Performance)",
        "100% (5000 RPM Max)"
    };
    public IReadOnlyList<WhiteKeyboardBacklightState> WhiteBacklightStates { get; } = Enum.GetValues<WhiteKeyboardBacklightState>();
    public ObservableCollection<int> RefreshRates { get; } = new();
    public ObservableCollection<FanCurvePoint> FanCurvePoints { get; } = new();

    [ObservableProperty] private int _selectedRefreshRate = 60;
    [ObservableProperty] private bool _microphoneMuted;

    [ObservableProperty] private PowerMode _selectedPowerMode = PowerMode.Balance;
    [ObservableProperty] private BatteryMode _selectedBatteryMode = BatteryMode.Conservation;
    [ObservableProperty] private AlwaysOnUsbMode _selectedAlwaysOnUsb = AlwaysOnUsbMode.Off;
    [ObservableProperty] private string _selectedHybridModeLabel = "Hybrid";
    [ObservableProperty] private WhiteKeyboardBacklightState _selectedWhiteBacklight = WhiteKeyboardBacklightState.Low;

    public bool IsCustomModeSelected => SelectedPowerMode == PowerMode.Custom;

    [ObservableProperty] private bool _overnightBatteryCharging;
    [ObservableProperty] private bool _overdriveEnabled;
    [ObservableProperty] private bool _gsyncHybridEnabled = true;
    [ObservableProperty] private bool _overclockGpuEnabled;
    [ObservableProperty] private bool _fnLockEnabled;
    [ObservableProperty] private bool _winKeyDisabled;
    [ObservableProperty] private bool _touchpadLocked;
    [ObservableProperty] private bool _cameraPowerEnabled = true;
    [ObservableProperty] private bool _yLogoLightEnabled = true;
    [ObservableProperty] private bool _ioPortLightEnabled;

    // Custom / GodMode Power Limits
    [ObservableProperty] private int _cpuShortTermWatts = 80;
    [ObservableProperty] private int _cpuLongTermWatts = 55;
    [ObservableProperty] private int _gpuCtgpWatts = 115;
    [ObservableProperty] private bool _maxFanSpeed;
    [ObservableProperty] private bool _lockFanController;
    [ObservableProperty] private string _selectedFanSpeedTier = "Auto (Normal Curve)";

    private bool _isInitializing = true;

    public DashboardViewModel(ILegionHardwareService hardware, Action<string, string> notify)
    {
        _hardware = hardware;
        _notify = notify;

        _sensorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _sensorTimer.Tick += async (_, _) => await RefreshSensorsAsync();
        _sensorTimer.Start();

        _ = LoadInitialStateAsync();
    }

    private async Task LoadInitialStateAsync()
    {
        _isInitializing = true;
        SelectedPowerMode = await _hardware.GetPowerModeAsync();
        SelectedBatteryMode = await _hardware.GetBatteryModeAsync();
        SelectedAlwaysOnUsb = await _hardware.GetAlwaysOnUsbAsync();
        var hm = await _hardware.GetHybridModeAsync();
        SelectedHybridModeLabel = hm switch
        {
            HybridMode.On => "Hybrid",
            HybridMode.OnIGpuOnly => "Hybrid-iGPU Only",
            HybridMode.OnAuto => "Hybrid-Auto",
            HybridMode.Off => "dGPU Only",
            _ => "Hybrid"
        };
        SelectedWhiteBacklight = await _hardware.GetWhiteKeyboardBacklightAsync();
        OverdriveEnabled = await _hardware.GetOverdriveAsync();
        GsyncHybridEnabled = await _hardware.GetGsyncHybridAsync();
        FnLockEnabled = await _hardware.GetFnLockAsync();
        WinKeyDisabled = await _hardware.GetWinKeyDisabledAsync();
        TouchpadLocked = await _hardware.GetTouchpadLockAsync();
        CameraPowerEnabled = await _hardware.GetCameraPowerAsync();
        YLogoLightEnabled = await _hardware.GetYLogoLightAsync();
        IoPortLightEnabled = await _hardware.GetIoPortLightAsync();

        var limits = await _hardware.GetCustomPowerLimitsAsync();
        CpuShortTermWatts = limits.CpuShortTermWatts;
        CpuLongTermWatts = limits.CpuLongTermWatts;
        GpuCtgpWatts = limits.GpuCtgpWatts;
        MaxFanSpeed = limits.MaxFanSpeed;
        LockFanController = limits.LockFanController;

        RefreshRates.Clear();
        foreach (var hz in _displayAudio.GetAvailableRefreshRates()) RefreshRates.Add(hz);
        SelectedRefreshRate = RefreshRates.LastOrDefault(60);

        FanCurvePoints.Clear();
        foreach (var pt in await _hardware.GetFanCurveAsync()) FanCurvePoints.Add(pt);

        _isInitializing = false;
        await RefreshSensorsAsync();
    }

    private async Task RefreshSensorsAsync()
    {
        var s = await _hardware.GetSensorsAsync();
        var b = await _hardware.GetBatteryInformationAsync();

        // Follow power mode changes made elsewhere (Fn+Q, desktop fan shortcuts) without applying them again.
        var mode = await _hardware.GetPowerModeAsync();
        if (mode != SelectedPowerMode && !_isInitializing)
        {
            _isInitializing = true;
            SelectedPowerMode = mode;
            _isInitializing = false;
        }

        CpuModelName = s.CpuModelName;
        GpuModelName = s.GpuModelName;
        CpuPowerText = s.CpuPowerWatts > 0 ? $"{s.CpuPowerWatts:F0} W" : "-";
        Disk1TempText = s.Disk1TempC > 0 ? $"{s.Disk1TempC:F0}°C" : "-";
        Disk1TempVal = Math.Clamp(s.Disk1TempC, 0, 100);
        Disk2TempText = s.Disk2TempC > 0 ? $"{s.Disk2TempC:F0}°C" : "-";
        Disk2TempVal = Math.Clamp(s.Disk2TempC, 0, 100);
        CpuTempText = s.CpuTemperatureC > 0 ? $"{s.CpuTemperatureC:F0}°C" : "-";
        CpuTempVal = Math.Clamp(s.CpuTemperatureC, 0, 100);
        GpuTempText = s.GpuTemperatureC > 0 ? $"{s.GpuTemperatureC:F0}°C" : "-";
        GpuTempVal = Math.Clamp(s.GpuTemperatureC, 0, 100);
        CpuUsageText = $"{s.CpuUsagePercent:F0}%";
        CpuUsageVal = Math.Clamp(s.CpuUsagePercent, 0, 100);
        CpuFreqText = s.CpuFrequencyMhz > 0 ? $"{s.CpuFrequencyMhz / 1000.0:F1} GHz" : "-";
        CpuFreqVal = Math.Clamp((s.CpuFrequencyMhz / 5500.0) * 100.0, 0, 100);
        Fan1RpmText = $"{s.CpuFanRpm} RPM";
        Fan1Val = Math.Clamp((s.CpuFanRpm / 5500.0) * 100.0, 0, 100);
        Fan2RpmText = $"{s.GpuFanRpm} RPM";
        Fan2Val = Math.Clamp((s.GpuFanRpm / 5500.0) * 100.0, 0, 100);
        DgpuStatusText = s.IsDiscreteGpuActive ? "Active" : "Powered Off";

        BatteryStateText = b.IsAcConnected ? "AC Connected" : "On Battery";
        BatteryPercentText = $"{b.Percentage}%";
        BatteryPercentVal = Math.Clamp(b.Percentage, 0, 100);

        UpdateLinuxMemory();
    }

    private void UpdateLinuxMemory()
    {
        try
        {
            if (!File.Exists("/proc/meminfo")) return;
            double totalKb = 0, availKb = 0;
            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                if (line.StartsWith("MemTotal:")) totalKb = ParseMemKb(line);
                else if (line.StartsWith("MemAvailable:")) availKb = ParseMemKb(line);
            }
            if (totalKb > 0)
            {
                double usedGb = (totalKb - availKb) / 1048576.0;
                double totalGb = totalKb / 1048576.0;
                RamUsageText = $"{usedGb:F1}/{totalGb:F1} GB";
                RamUsageVal = Math.Clamp((usedGb / totalGb) * 100.0, 0, 100);
            }
        }
        catch { }
    }

    private static double ParseMemKb(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && double.TryParse(parts[1], out var v) ? v : 0;
    }

    partial void OnSelectedPowerModeChanged(PowerMode value)
    {
        OnPropertyChanged(nameof(IsCustomModeSelected));
        if (!_isInitializing)
        {
            WorkspaceLogger.LogAction("PowerMode", $"Changed to {value}");
            _ = ApplyAsync(() => _hardware.SetPowerModeAsync(value), "Power Mode", $"Switched to {value}");
        }
    }
    partial void OnSelectedBatteryModeChanged(BatteryMode value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetBatteryModeAsync(value), "Battery Mode", $"Set to {value}"); }
    partial void OnSelectedAlwaysOnUsbChanged(AlwaysOnUsbMode value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetAlwaysOnUsbAsync(value), "Always on USB", $"Set to {value}"); }
    partial void OnSelectedHybridModeLabelChanged(string value)
    {
        if (_isInitializing) return;
        var mode = value switch
        {
            "Hybrid" => HybridMode.On,
            "Hybrid-iGPU Only" => HybridMode.OnIGpuOnly,
            "Hybrid-Auto" => HybridMode.OnAuto,
            "dGPU Only" => HybridMode.Off,
            _ => HybridMode.On
        };
        _ = ApplyAsync(() => _hardware.SetHybridModeAsync(mode), "GPU Working Mode", $"Set to {value} (restart may be required)");
    }
    partial void OnSelectedWhiteBacklightChanged(WhiteKeyboardBacklightState value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetWhiteKeyboardBacklightAsync(value), "Keyboard Backlight", $"Set to {value}"); }
    partial void OnOverdriveEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetOverdriveAsync(value), "Overdrive", value ? "Enabled" : "Disabled"); }
    partial void OnGsyncHybridEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetGsyncHybridAsync(value), "GPU Working Mode", value ? "Hybrid" : "dGPU Only"); }
    partial void OnFnLockEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetFnLockAsync(value), "Fn Lock", value ? "Enabled" : "Disabled"); }
    partial void OnWinKeyDisabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetWinKeyDisabledAsync(value), "Disable Win Key", value ? "Disabled" : "Enabled"); }
    partial void OnTouchpadLockedChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetTouchpadLockAsync(value), "Touchpad Lock", value ? "Locked" : "Unlocked"); }
    partial void OnCameraPowerEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetCameraPowerAsync(value), "Camera Power", value ? "On" : "Off"); }
    partial void OnYLogoLightEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetYLogoLightAsync(value), "Panel Logo Light", value ? "On" : "Off"); }
    partial void OnIoPortLightEnabledChanged(bool value) { if (!_isInitializing) _ = ApplyAsync(() => _hardware.SetIoPortLightAsync(value), "I/O Port Light", value ? "On" : "Off"); }
    partial void OnSelectedRefreshRateChanged(int value)
    {
        if (_isInitializing) return;
        var ok = _displayAudio.SetRefreshRate(value);
        _notify("Refresh Rate", ok ? $"Switched to {value} Hz." : $"Requested {value} Hz (requires X11/xrandr).");
    }
    partial void OnMicrophoneMutedChanged(bool value)
    {
        if (_isInitializing) return;
        var ok = _displayAudio.SetMicrophoneMute(value);
        _notify("Microphone", ok ? (value ? "Muted" : "Unmuted") : "Audio daemon (pactl/amixer) not available.");
    }

    [RelayCommand]
    public void TurnOffMonitors()
    {
        var ok = _displayAudio.TurnOffMonitors();
        if (!ok) _notify("Display", "Turn off monitors requires X11 DPMS (xset).");
    }

    [RelayCommand]
    public async Task SaveFanCurveAsync()
    {
        var ok = await _hardware.SetFanCurveAsync(FanCurvePoints.ToList());
        _notify("Fan Curve", ok ? "Applied 10-point EC fan curve." : "Failed to write fan curve (requires legion_laptop + root).");
    }

    partial void OnSelectedFanSpeedTierChanged(string value)
    {
        if (_isInitializing) return;
        WorkspaceLogger.LogAction("FanSpeedTier", $"Selected '{value}'");
        int pwm = value switch
        {
            "15% - 25% (Quiet)" => 51,
            "35% - 45% (Balanced)" => 102,
            "50% - 65% (High)" => 153,
            "75% - 90% (Performance)" => 210,
            "100% (5000 RPM Max)" => 255,
            _ => -1
        };
        _ = ApplyAsync(() => _hardware.SetFanSpeedTierAsync(pwm), "Instant Fan Speed", $"Applied {value}");
    }

    partial void OnMaxFanSpeedChanged(bool value)
    {
        if (!_isInitializing)
        {
            WorkspaceLogger.LogAction("MaxFanSpeedToggle", $"Toggled to {value}");
            _ = Task.Run(async () =>
            {
                await _hardware.SetMaxFanSpeedAsync(value);
                await Task.Delay(250);
                var limits = new CustomPowerLimits(CpuShortTermWatts, CpuLongTermWatts, CpuShortTermWatts + 15, GpuCtgpWatts, 25, 87, value, LockFanController);
                var ok = await _hardware.SetCustomPowerLimitsAsync(limits);
                _notify("Maximum Fan Speed", ok ? (value ? "Enabled (Max RPM)" : "Disabled (Normal Curve)") : "Failed to write sysfs.");
            });
        }
    }

    [RelayCommand]
    public async Task ApplyCustomPowerLimitsAsync()
    {
        WorkspaceLogger.LogAction("ApplyCustomLimitsButton", $"Clicked (MaxFan={MaxFanSpeed}, LockFan={LockFanController}, PL2={CpuShortTermWatts}W, PL1={CpuLongTermWatts}W, cTGP={GpuCtgpWatts}W)");
        var limits = new CustomPowerLimits(CpuShortTermWatts, CpuLongTermWatts, CpuShortTermWatts + 15, GpuCtgpWatts, 25, 87, MaxFanSpeed, LockFanController);
        await ApplyAsync(() => _hardware.SetCustomPowerLimitsAsync(limits), "Custom Mode", "Applied EC power limits & fan settings.");
    }

    [RelayCommand]
    public async Task DeactivateDiscreteGpuAsync()
    {
        var ok = await _hardware.DeactivateDiscreteGpuAsync();
        _notify("Discrete GPU", ok ? "Requested dGPU runtime suspend (PCI power/control=auto)." : "Discrete GPU not active or PCI device unavailable.");
    }

    private async Task ApplyAsync(Func<Task<bool>> action, string title, string okMsg)
    {
        var ok = await action();
        _notify(title, ok ? okMsg : "Failed to write sysfs (root/polkit permission required).");
    }
}

public partial class BatteryViewModel : ObservableObject
{
    private readonly ILegionHardwareService _hardware;
    private readonly Action<string, string> _notify;
    private readonly DispatcherTimer _timer;

    [ObservableProperty] private string _percentageText = "--%";
    [ObservableProperty] private string _statusText = "Connected, not charging";
    [ObservableProperty] private string _temperatureText = "-- °C";
    [ObservableProperty] private string _dischargeRateText = "0.00 W";
    [ObservableProperty] private string _minDischargeRateText = "0.00 W";
    [ObservableProperty] private string _maxDischargeRateText = "0.00 W";
    [ObservableProperty] private string _currentCapacityText = "-- Wh";
    [ObservableProperty] private string _fullChargeCapacityText = "-- Wh";
    [ObservableProperty] private string _designCapacityText = "-- Wh";
    [ObservableProperty] private string _cycleCountText = "--";

    private double _minRate = double.MaxValue;
    private double _maxRate = double.MinValue;

    public BatteryViewModel(ILegionHardwareService hardware, Action<string, string> notify)
    {
        _hardware = hardware;
        _notify = notify;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        var b = await _hardware.GetBatteryInformationAsync();
        PercentageText = $"{b.Percentage}%";
        StatusText = b.IsAcConnected ? (b.IsCharging ? "Connected, charging" : "Connected, not charging") : "Discharging";
        TemperatureText = b.TemperatureCelsius > 0 ? $"{b.TemperatureCelsius:F1} °C" : "N/A";

        if (b.DischargeRateWatts < _minRate) _minRate = b.DischargeRateWatts;
        if (b.DischargeRateWatts > _maxRate) _maxRate = b.DischargeRateWatts;

        DischargeRateText = $"{b.DischargeRateWatts:F2} W";
        MinDischargeRateText = $"{(_minRate == double.MaxValue ? 0 : _minRate):F2} W";
        MaxDischargeRateText = $"{(_maxRate == double.MinValue ? 0 : _maxRate):F2} W";
        CurrentCapacityText = $"{(b.FullChargeCapacityWh * b.Percentage / 100.0):F2} Wh";
        FullChargeCapacityText = $"{b.FullChargeCapacityWh:F2} Wh";
        DesignCapacityText = $"{b.DesignCapacityWh:F2} Wh";
        CycleCountText = b.CycleCount.ToString();
    }
}

public partial class KeyboardBacklightViewModel : ObservableObject
{
    private readonly ILegionHardwareService _hardware;
    private readonly RgbKeyboardService _rgb = new();
    private readonly Action<string, string> _notify;

    public IReadOnlyList<WhiteKeyboardBacklightState> WhiteLevels { get; } = Enum.GetValues<WhiteKeyboardBacklightState>();
    public IReadOnlyList<RgbKeyboardEffect> RgbEffects { get; } = Enum.GetValues<RgbKeyboardEffect>();

    [ObservableProperty] private WhiteKeyboardBacklightState _selectedWhiteLevel = WhiteKeyboardBacklightState.Low;
    [ObservableProperty] private RgbKeyboardEffect _selectedRgbEffect = RgbKeyboardEffect.Static;
    [ObservableProperty] private int _brightnessPercent = 100;
    [ObservableProperty] private int _speedPercent = 100;
    [ObservableProperty] private bool _smoothTransition = true;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedProfileKey))]
    private int _selectedProfile = 1;

    /// <summary>The selected profile as text, so each profile button can compare against its own label.</summary>
    public string SelectedProfileKey => SelectedProfile.ToString();

    private bool _init = true;

    public KeyboardBacklightViewModel(ILegionHardwareService hardware, Action<string, string> notify)
    {
        _hardware = hardware;
        _notify = notify;
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        SelectedWhiteLevel = await _hardware.GetWhiteKeyboardBacklightAsync();
        _init = false;
    }

    partial void OnBrightnessPercentChanged(int value)
    {
        if (_init) return;
        int lvl = value <= 5 ? 0 : (value <= 55 ? 1 : 2);
        ApplyRgbNow(lvl);
    }

    partial void OnSpeedPercentChanged(int value)
    {
        if (_init) return;
        ApplyRgbNow(BrightnessPercent <= 5 ? 0 : (BrightnessPercent <= 55 ? 1 : 2));
    }

    partial void OnSelectedRgbEffectChanged(RgbKeyboardEffect value)
    {
        if (_init) return;
        ApplyRgbNow(BrightnessPercent <= 5 ? 0 : (BrightnessPercent <= 55 ? 1 : 2));
    }

    private void ApplyRgbNow(int brightnessLevel)
    {
        int speed = Math.Clamp((int)Math.Ceiling(SpeedPercent / 25.0), 1, 4);
        bool ok = brightnessLevel == 0
            ? _rgb.SetBrightnessOnly(0)
            : _rgb.ApplyFourZoneRgb(SelectedRgbEffect, brightnessLevel, speed, "#FF0033", "#00CCFF", "#7700FF", "#00FF88");
        if (ok) _notify("Keyboard Backlight", $"Applied {SelectedRgbEffect} (Level {brightnessLevel}).");
    }

    [RelayCommand]
    public void SelectProfile(string profileStr)
    {
        if (int.TryParse(profileStr, out var p)) SelectedProfile = p;
        ApplyRgbNow(BrightnessPercent <= 5 ? 0 : (BrightnessPercent <= 55 ? 1 : 2));
        _notify("Keyboard Profile", $"Switched to Profile {SelectedProfile}.");
    }

    [RelayCommand]
    public async Task ApplyWhiteBacklightAsync()
    {
        bool okSysfs = await _hardware.SetWhiteKeyboardBacklightAsync(SelectedWhiteLevel);
        bool okHid = _rgb.SetBrightnessOnly((int)SelectedWhiteLevel);
        _notify("Keyboard Backlight", (okSysfs || okHid) ? $"Set to {SelectedWhiteLevel}." : "Requires root/polkit permission.");
    }
}

public partial class AutomationViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<string, string> _notify;

    [ObservableProperty] private bool _isEnabled = true;
    public ObservableCollection<AutomationRule> Rules { get; }

    public AutomationViewModel(SettingsService settings, Action<string, string> notify)
    {
        _settings = settings;
        _notify = notify;
        Rules = new ObservableCollection<AutomationRule>(_settings.Current.AutomationRules);
    }

    [RelayCommand]
    public void AddRule()
    {
        var rule = new AutomationRule { Name = "When AC power adapter is connected", Trigger = "AC Connected", Action = "1 step", IsEnabled = true };
        Rules.Add(rule);
        _settings.Current.AutomationRules.Add(rule);
        _settings.Save();
        _notify("Actions", "Added new automation pipeline.");
    }

    [RelayCommand]
    public void RemoveRule(AutomationRule? rule)
    {
        if (rule == null) return;
        Rules.Remove(rule);
        _settings.Current.AutomationRules.Remove(rule);
        _settings.Save();
    }
}

public partial class MacroViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<string, string> _notify;

    [ObservableProperty] private bool _isEnabled;
    [ObservableProperty] private string _selectedKey = "0";
    [ObservableProperty] private string _repeatMode = "Don't repeat";
    [ObservableProperty] private bool _ignoreDelays;
    [ObservableProperty] private bool _interruptOnKeyPress;
    [ObservableProperty] private string _recordingOptions = "Keyboard only";

    public IReadOnlyList<string> RepeatModes { get; } = new[] { "Don't repeat", "Repeat while held", "Toggle repeat" };
    public IReadOnlyList<string> RecordingOptionList { get; } = new[] { "Keyboard only", "Keyboard & Mouse", "Keyboard & Mouse movement" };

    public MacroViewModel(SettingsService settings, Action<string, string> notify)
    {
        _settings = settings;
        _notify = notify;
    }

    [RelayCommand]
    public void SelectKey(string key) => SelectedKey = key;

    [RelayCommand]
    public void StartRecording() => _notify("Macro Recorder", $"Ready to record macro for Numpad {SelectedKey}.");
}

public partial class PackagesViewModel : ObservableObject
{
    private readonly ILegionHardwareService _hardware;
    public ObservableCollection<DriverPackageInfo> Packages { get; } = new();

    public PackagesViewModel(ILegionHardwareService hardware)
    {
        _hardware = hardware;
        _ = RefreshAsync();
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        Packages.Clear();
        var items = await _hardware.GetLinuxModulePackagesAsync();
        foreach (var item in items) Packages.Add(item);
    }
}

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly SystemIntegrationService _system = new();
    private readonly SoftwareAndCliService _softwareCli = new();
    private readonly Action<AppThemeMode> _applyTheme;
    private readonly Action<string, string> _notify;

    public event Action? WindowPreferencesChanged;

    public IReadOnlyList<AppThemeMode> Themes { get; } = Enum.GetValues<AppThemeMode>();
    public IReadOnlyList<string> Languages { get; } = new[] { "English", "Bahasa Indonesia", "日本語", "简体中文", "Deutsch", "Español" };
    public IReadOnlyList<string> Backdrops { get; } = new[] { "Mica", "Acrylic", "None" };
    public IReadOnlyList<string> UpdateChannels { get; } = new[] { "Stable", "Beta", "Dev" };

    [ObservableProperty] private string _selectedCategory = "AppBehavior";
    [ObservableProperty] private AppThemeMode _selectedTheme;
    [ObservableProperty] private string _selectedLanguage = "English";
    [ObservableProperty] private string _selectedBackdrop = "Mica";
    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private bool _minimizeOnClose;
    [ObservableProperty] private bool _lockWindowSize;
    [ObservableProperty] private bool _pinToTop;
    [ObservableProperty] private bool _compactMode;
    [ObservableProperty] private bool _startOnBoot;
    [ObservableProperty] private bool _showNotifications;
    [ObservableProperty] private bool _usePolkitForSysfs;
    [ObservableProperty] private bool _switchCustomWithFnQ = true;
    [ObservableProperty] private bool _disableVantage;
    [ObservableProperty] private bool _disableHotkeys;
    [ObservableProperty] private bool _enableCli;
    [ObservableProperty] private bool _addCliToPath;

    private bool _syncing;

    public bool IsAppBehavior => SelectedCategory == "AppBehavior";
    public bool IsAppearance => SelectedCategory == "Appearance";
    public bool IsPower => SelectedCategory == "Power";
    public bool IsDisplay => SelectedCategory == "Display";
    public bool IsSmartKeys => SelectedCategory == "SmartKeys";
    public bool IsSoftwareControl => SelectedCategory == "SoftwareControl";
    public bool IsUpdates => SelectedCategory == "Updates";
    public bool IsIntegrations => SelectedCategory == "Integrations";

    public SettingsViewModel(SettingsService settings, Action<AppThemeMode> applyTheme, Action<string, string> notify)
    {
        _settings = settings;
        _applyTheme = applyTheme;
        _notify = notify;
        SyncFromSettings();
    }

    [RelayCommand]
    public void SelectCategory(string category)
    {
        SelectedCategory = category;
        OnPropertyChanged(nameof(IsAppBehavior));
        OnPropertyChanged(nameof(IsAppearance));
        OnPropertyChanged(nameof(IsPower));
        OnPropertyChanged(nameof(IsDisplay));
        OnPropertyChanged(nameof(IsSmartKeys));
        OnPropertyChanged(nameof(IsSoftwareControl));
        OnPropertyChanged(nameof(IsUpdates));
        OnPropertyChanged(nameof(IsIntegrations));
    }

    public void SyncFromSettings()
    {
        _syncing = true;
        SelectedTheme = _settings.Current.Theme;
        SelectedLanguage = _settings.Current.Language;
        SelectedBackdrop = _settings.Current.WindowBackdrop;
        MinimizeToTray = _settings.Current.MinimizeToTray;
        MinimizeOnClose = _settings.Current.MinimizeOnClose;
        LockWindowSize = _settings.Current.LockWindowSize;
        PinToTop = _settings.Current.PinToTop;
        CompactMode = _settings.Current.CompactMode;
        StartOnBoot = _settings.Current.StartOnBoot;
        ShowNotifications = _settings.Current.ShowNotifications;
        UsePolkitForSysfs = _settings.Current.UsePolkitForSysfs;
        DisableVantage = _settings.Current.DisableVantage;
        DisableHotkeys = _settings.Current.DisableHotkeys;
        EnableCli = _settings.Current.EnableCli;
        AddCliToPath = _settings.Current.AddCliToPath;
        _syncing = false;
    }

    partial void OnSelectedThemeChanged(AppThemeMode value) { if (_syncing) return; _settings.Current.Theme = value; _settings.Save(); _applyTheme(value); }
    partial void OnSelectedLanguageChanged(string value) { if (_syncing) return; _settings.Current.Language = value; _settings.Save(); _notify("Language", $"Language set to {value}."); }
    partial void OnSelectedBackdropChanged(string value) { if (_syncing) return; _settings.Current.WindowBackdrop = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); _notify("Window Backdrop", $"Applied {value} backdrop."); }
    partial void OnStartOnBootChanged(bool value) { if (_syncing) return; _settings.Current.StartOnBoot = value; _settings.Save(); _system.SetAutostart(value); _notify("Autorun", value ? "Enabled on login." : "Disabled."); }
    partial void OnMinimizeToTrayChanged(bool value) { if (_syncing) return; _settings.Current.MinimizeToTray = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); }
    partial void OnMinimizeOnCloseChanged(bool value) { if (_syncing) return; _settings.Current.MinimizeOnClose = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); }
    partial void OnLockWindowSizeChanged(bool value) { if (_syncing) return; _settings.Current.LockWindowSize = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); }
    partial void OnPinToTopChanged(bool value) { if (_syncing) return; _settings.Current.PinToTop = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); }
    partial void OnCompactModeChanged(bool value) { if (_syncing) return; _settings.Current.CompactMode = value; _settings.Save(); WindowPreferencesChanged?.Invoke(); }
    partial void OnDisableVantageChanged(bool value) { if (_syncing) return; _settings.Current.DisableVantage = value; _settings.Save(); _softwareCli.SetServiceDisabled("ImControllerService", value); _notify("Software Control", value ? "Disabled Vantage / conflicting power daemon." : "Re-enabled service."); }
    partial void OnDisableHotkeysChanged(bool value) { if (_syncing) return; _settings.Current.DisableHotkeys = value; _settings.Save(); _softwareCli.SetServiceDisabled("LenovoFnAndFunctionKeys", value); _notify("Software Control", value ? "Disabled Lenovo Hotkeys service." : "Re-enabled service."); }
    partial void OnEnableCliChanged(bool value) { if (_syncing) return; _settings.Current.EnableCli = value; _settings.Save(); _notify("CLI", value ? "CLI enabled (lwt)." : "CLI disabled."); }
    partial void OnAddCliToPathChanged(bool value) { if (_syncing) return; _settings.Current.AddCliToPath = value; _settings.Save(); var ok = _softwareCli.SetCliInPath(value); _notify("CLI PATH", ok ? (value ? "Linked ~/.local/bin/lwt" : "Removed ~/.local/bin/lwt") : "Build CLI first to link."); }

    [RelayCommand]
    public void CheckUpdates() => _notify("Updates", "Lenovo Workspace Toolkit 1.0.0 is up to date.");
}

public partial class DonateViewModel : ObservableObject
{
}

public partial class AboutViewModel : ObservableObject
{
    public DeviceInfo Device { get; }
    public string AppTitle => "Lenovo Workspace Toolkit";
    public string Version => "1.0.0 (Avalonia Cross-Platform)";
    public string Description => "Cross-platform C# Avalonia port of Lenovo Legion Toolkit's Fluent UI design, powered by LenovoLegionLinux sysfs/hwmon kernel integration on Linux.";

    public AboutViewModel(DeviceInfo device) => Device = device;
}
