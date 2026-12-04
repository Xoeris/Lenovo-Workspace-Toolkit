using System.Runtime.InteropServices;

namespace LenovoWorkspaceToolkit.Core.Services;

public static class HardwareServiceFactory
{
    public static ILegionHardwareService Create()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            WorkspaceLogger.Info("Hardware", "Initialized LinuxLegionHardwareService (LenovoLegionLinux sysfs/hwmon/ACPI).");
            return new LinuxLegionHardwareService();
        }

        WorkspaceLogger.Info("Hardware", "Initialized Cross-Platform LegionHardwareService.");
        return new LinuxLegionHardwareService();
    }
}
