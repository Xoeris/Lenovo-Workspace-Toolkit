using LenovoWorkspaceToolkit.Core.Models;

namespace LenovoWorkspaceToolkit.Core.Services;

public interface ILegionHardwareService
{
    DeviceInfo GetDeviceInfo();
    Task<BatteryInformation> GetBatteryInformationAsync();
    Task<SensorSnapshot> GetSensorsAsync();

    // Power & Performance
    Task<PowerMode> GetPowerModeAsync();
    Task<bool> SetPowerModeAsync(PowerMode mode);

    Task<BatteryMode> GetBatteryModeAsync();
    Task<bool> SetBatteryModeAsync(BatteryMode mode);

    Task<AlwaysOnUsbMode> GetAlwaysOnUsbAsync();
    Task<bool> SetAlwaysOnUsbAsync(AlwaysOnUsbMode mode);

    // Graphics & Display
    Task<bool> GetOverdriveAsync();
    Task<bool> SetOverdriveAsync(bool enabled);

    Task<bool> GetGsyncHybridAsync();
    Task<bool> SetGsyncHybridAsync(bool enabled);

    Task<HybridMode> GetHybridModeAsync();
    Task<bool> SetHybridModeAsync(HybridMode mode);

    Task<bool> DeactivateDiscreteGpuAsync();

    // Input & Peripherals
    Task<bool> GetFnLockAsync();
    Task<bool> SetFnLockAsync(bool enabled);

    Task<bool> GetWinKeyDisabledAsync();
    Task<bool> SetWinKeyDisabledAsync(bool disabled);

    Task<bool> GetTouchpadLockAsync();
    Task<bool> SetTouchpadLockAsync(bool locked);

    Task<bool> GetCameraPowerAsync();
    Task<bool> SetCameraPowerAsync(bool enabled);

    // Lighting
    Task<bool> GetYLogoLightAsync();
    Task<bool> SetYLogoLightAsync(bool enabled);

    Task<bool> GetIoPortLightAsync();
    Task<bool> SetIoPortLightAsync(bool enabled);

    Task<WhiteKeyboardBacklightState> GetWhiteKeyboardBacklightAsync();
    Task<bool> SetWhiteKeyboardBacklightAsync(WhiteKeyboardBacklightState state);

    // Custom / GodMode Fan & Power Limits
    Task<List<FanCurvePoint>> GetFanCurveAsync();
    Task<bool> SetFanCurveAsync(List<FanCurvePoint> points);

    Task<CustomPowerLimits> GetCustomPowerLimitsAsync();
    Task<bool> SetCustomPowerLimitsAsync(CustomPowerLimits limits);
    Task<bool> SetMaxFanSpeedAsync(bool enabled);
    Task<bool> SetFanSpeedTierAsync(int targetPwm);

    // Diagnostics / Packages
    Task<List<DriverPackageInfo>> GetLinuxModulePackagesAsync();
}
