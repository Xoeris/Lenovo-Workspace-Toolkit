namespace LenovoWorkspaceToolkit.Lib.Models;

public enum PowerMode
{
    Quiet,
    Balance,
    Performance,
    Extreme,
    Custom
}

public enum BatteryMode
{
    Conservation,
    Normal,
    RapidCharge
}

public enum AlwaysOnUsbMode
{
    Off,
    OnWhenSleeping,
    OnAlways
}

public enum HybridMode
{
    On,
    OnIGpuOnly,
    OnAuto,
    Off
}

public enum WhiteKeyboardBacklightState
{
    Off = 0,
    Low = 1,
    High = 2
}

public enum RgbKeyboardEffect
{
    Static,
    Breath,
    Smooth,
    WaveLeft,
    WaveRight
}

public enum AppThemeMode
{
    System,
    Dark,
    Light
}

public record DeviceInfo(
    string Vendor,
    string Model,
    string BiosVersion,
    string OsDescription,
    bool IsLegionKernelModuleLoaded,
    bool IsIdeapadAcpiLoaded,
    bool HasRootWriteAccess,
    string SysfsBasePath,
    string MachineType = "",
    string BiosDate = "",
    string EcFirmware = "",
    string CpuName = "",
    string GpuName = "",
    double MemoryGb = 0);

public record BatteryInformation(
    bool IsPresent,
    bool IsCharging,
    bool IsAcConnected,
    int Percentage,
    double DischargeRateWatts,
    double VoltageVolts,
    double TemperatureCelsius,
    double FullChargeCapacityWh,
    double DesignCapacityWh,
    int CycleCount,
    string StatusText,
    string ManufactureDate,
    double BatteryHealthPercent);

public record SensorSnapshot(
    double CpuTemperatureC,
    double GpuTemperatureC,
    double CpuUsagePercent,
    double GpuUsagePercent,
    int CpuFanRpm,
    int GpuFanRpm,
    double CpuFrequencyMhz,
    double GpuFrequencyMhz,
    bool IsDiscreteGpuActive,
    string CpuModelName = "CPU",
    string GpuModelName = "GPU",
    double Disk1TempC = 0,
    double Disk2TempC = 0,
    double CpuPowerWatts = 0);

public record FanCurvePoint(int PointIndex, int TemperatureC, int Fan1SpeedRpm, int Fan2SpeedRpm);

public record CustomPowerLimits(
    int CpuShortTermWatts,
    int CpuLongTermWatts,
    int CpuPeakWatts,
    int GpuCtgpWatts,
    int GpuPpabWatts,
    int GpuTempLimitC,
    bool MaxFanSpeed,
    bool LockFanController);

public record KeyboardBacklightState(
    WhiteKeyboardBacklightState WhiteLevel,
    RgbKeyboardEffect RgbEffect,
    int RgbBrightness,
    int RgbSpeed,
    string Zone1Hex,
    string Zone2Hex,
    string Zone3Hex,
    string Zone4Hex);

public class AutomationRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New Rule";
    public string Trigger { get; set; } = "AC Connected";
    public string Action { get; set; } = "Set Power Mode: Performance";
    public bool IsEnabled { get; set; } = true;
}

public class MacroSequence
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New Macro";
    public string Shortcut { get; set; } = "Ctrl+Shift+M";
    public string StepsSummary { get; set; } = "KeyDown(F1) -> Delay(50ms) -> KeyUp(F1)";
    public bool IsEnabled { get; set; } = true;
}

public record DriverPackageInfo(
    string Name,
    string Category,
    string Version,
    string Status,
    string Description);

public class AppSettings
{
    public AppThemeMode Theme { get; set; } = AppThemeMode.Dark;
    public string Language { get; set; } = "English";
    public string WindowBackdrop { get; set; } = "Mica";
    public string AccentColorHex { get; set; } = "#0078D4";
    public bool MinimizeToTray { get; set; } = true;
    public bool MinimizeOnClose { get; set; } = false;
    public bool LockWindowSize { get; set; } = false;
    public bool PinToTop { get; set; } = false;
    public bool CompactMode { get; set; } = false;
    public bool StartOnBoot { get; set; } = false;
    public bool ShowNotifications { get; set; } = true;
    public bool UsePolkitForSysfs { get; set; } = true;
    public bool DisableVantage { get; set; } = false;
    public bool DisableHotkeys { get; set; } = false;
    public bool EnableCli { get; set; } = false;
    public bool AddCliToPath { get; set; } = false;
    public int SensorPollingIntervalMs { get; set; } = 2000;
    public List<AutomationRule> AutomationRules { get; set; } = new();
    public List<MacroSequence> Macros { get; set; } = new();
}
