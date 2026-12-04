using LenovoWorkspaceToolkit.Core.Models;
using LenovoWorkspaceToolkit.Core.Services;

var hardware = HardwareServiceFactory.Create();

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    Console.WriteLine("Lenovo Workspace Toolkit CLI (lwt)");
    Console.WriteLine("Usage:");
    Console.WriteLine("  lwt info");
    Console.WriteLine("  lwt sensors");
    Console.WriteLine("  lwt power get | set <Quiet|Balance|Performance|Extreme|Custom>");
    Console.WriteLine("  lwt battery get | set <Conservation|Normal|RapidCharge>");
    Console.WriteLine("  lwt fan <auto|1|2|3|4|max>");
    return 0;
}

switch (args[0].ToLowerInvariant())
{
    case "info":
        var info = hardware.GetDeviceInfo();
        Console.WriteLine($"Vendor: {info.Vendor}");
        Console.WriteLine($"Model:  {info.Model}");
        Console.WriteLine($"BIOS:   {info.BiosVersion}");
        Console.WriteLine($"OS:     {info.OsDescription}");
        Console.WriteLine($"Sysfs:  {info.SysfsBasePath}");
        return 0;

    case "sensors":
        var s = await hardware.GetSensorsAsync();
        Console.WriteLine($"CPU:   {s.CpuModelName} | {s.CpuTemperatureC:F1}°C | {s.CpuUsagePercent:F0}% | {s.CpuFrequencyMhz:F0} MHz | {s.CpuPowerWatts:F1} W");
        Console.WriteLine($"GPU:   {s.GpuModelName} | {s.GpuTemperatureC:F1}°C | Active: {s.IsDiscreteGpuActive}");
        Console.WriteLine($"Fans:  CPU {s.CpuFanRpm} RPM | GPU {s.GpuFanRpm} RPM");
        Console.WriteLine($"Disks: Disk1 {s.Disk1TempC:F0}°C | Disk2 {s.Disk2TempC:F0}°C");
        return 0;

    case "power":
        if (args.Length >= 2 && args[1].Equals("get", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine(await hardware.GetPowerModeAsync());
            return 0;
        }
        if (args.Length >= 3 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase) &&
            Enum.TryParse<PowerMode>(args[2], true, out var pm))
        {
            var ok = await hardware.SetPowerModeAsync(pm);
            Console.WriteLine(ok ? $"Power Mode set to {pm}." : "Failed (root permission required).");
            return ok ? 0 : 1;
        }
        break;

    case "battery":
        if (args.Length >= 2 && args[1].Equals("get", StringComparison.OrdinalIgnoreCase))
        {
            var b = await hardware.GetBatteryInformationAsync();
            var bm = await hardware.GetBatteryModeAsync();
            Console.WriteLine($"Mode: {bm} | {b.Percentage}% ({b.StatusText}) | {b.DischargeRateWatts:F2} W | Health: {b.BatteryHealthPercent:F1}%");
            return 0;
        }
        if (args.Length >= 3 && args[1].Equals("set", StringComparison.OrdinalIgnoreCase) &&
            Enum.TryParse<BatteryMode>(args[2], true, out var mode))
        {
            var ok = await hardware.SetBatteryModeAsync(mode);
            Console.WriteLine(ok ? $"Battery Mode set to {mode}." : "Failed (root permission required).");
            return ok ? 0 : 1;
        }
        break;

    case "fan":
        if (args.Length >= 2)
        {
            int pwm = args[1].ToLowerInvariant() switch
            {
                "auto" or "0" => -1,
                "1" => 51,
                "2" => 102,
                "3" => 153,
                "4" => 210,
                "max" or "5" => 255,
                _ => -999
            };
            if (pwm != -999)
            {
                var ok = await hardware.SetFanSpeedTierAsync(pwm);
                Console.WriteLine(ok ? $"Instant Fan Speed set to {args[1]}." : "Failed (root permission required).");
                return ok ? 0 : 1;
            }
        }
        break;
}

Console.Error.WriteLine("Invalid command. Run 'lwt --help'.");
return 1;
