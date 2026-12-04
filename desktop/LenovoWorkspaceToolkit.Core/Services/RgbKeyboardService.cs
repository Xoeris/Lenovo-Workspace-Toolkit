using System.Globalization;
using System.Runtime.InteropServices;
using LenovoWorkspaceToolkit.Core.Models;

namespace LenovoWorkspaceToolkit.Core.Services;

/// <summary>
/// Sends Lenovo 4-Zone RGB USB HID Feature Reports (0xCC, 0x16, ...) on Linux via ioctl(HIDIOCSFEATURE)
/// on /dev/hidraw* (supports ITE 048D:C984 / C982 / C975 / C965 / C955 etc.).
/// </summary>
public class RgbKeyboardService
{
    // Linux _IOWR('H', 0x06, len) = (3 << 30) | (len << 16) | ('H' << 8) | 0x06
    private static ulong Hidiocsfeature(int length) =>
        (3UL << 30) | ((ulong)length << 16) | ((ulong)'H' << 8) | 0x06UL;

    [DllImport("libc", SetLastError = true)]
    private static extern int open(string pathname, int flags);

    [DllImport("libc", SetLastError = true)]
    private static extern int close(int fd);

    [DllImport("libc", SetLastError = true)]
    private static extern int ioctl(int fd, ulong request, byte[] data);

    private const int O_RDWR = 2;

    public bool ApplyFourZoneRgb(RgbKeyboardEffect effect, int brightness, int speed, string z1, string z2, string z3, string z4)
    {
        var packet = BuildFourZonePacket(effect, brightness, speed, z1, z2, z3, z4);
        var devices = FindLenovoRgbHidrawDevices();
        if (devices.Count == 0)
        {
            WorkspaceLogger.Warn("RGB", "No Lenovo/ITE 048D hidraw device found.");
            return false;
        }

        bool anyOk = false;
        foreach (var devPath in devices)
        {
            if (SendFeatureReport(devPath, packet))
            {
                WorkspaceLogger.Info("RGB", $"Sent 33-byte HIDIOCSFEATURE report to {devPath} ({effect}, brightness={brightness}).");
                anyOk = true;
            }
        }
        return anyOk;
    }

    public bool SetBrightnessOnly(int brightnessLevel0To2)
    {
        // Level 0 = Off (black static), 1 = Low, 2 = High
        if (brightnessLevel0To2 <= 0)
            return ApplyFourZoneRgb(RgbKeyboardEffect.Static, 1, 1, "#000000", "#000000", "#000000", "#000000");

        return ApplyFourZoneRgb(RgbKeyboardEffect.Static, Math.Clamp(brightnessLevel0To2, 1, 2), 2, "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF");
    }

    private static bool SendFeatureReport(string devPath, byte[] report)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return false;

        int fd = open(devPath, O_RDWR);
        if (fd < 0) return false;

        try
        {
            int res = ioctl(fd, Hidiocsfeature(report.Length), report);
            return res >= 0;
        }
        finally
        {
            close(fd);
        }
    }

    public static byte[] BuildFourZonePacket(RgbKeyboardEffect effect, int brightness, int speed, string z1, string z2, string z3, string z4)
    {
        var data = new byte[33];
        data[0] = 0xCC;
        data[1] = 0x16;
        data[2] = effect switch
        {
            RgbKeyboardEffect.Static => 0x01,
            RgbKeyboardEffect.Breath => 0x03,
            RgbKeyboardEffect.Smooth => 0x04,
            RgbKeyboardEffect.WaveLeft => 0x06,
            RgbKeyboardEffect.WaveRight => 0x06,
            _ => 0x01
        };
        data[3] = (byte)Math.Clamp(speed, 1, 4);
        data[4] = (byte)Math.Clamp(brightness, 1, 2);

        WriteRgb(data, 5, z1);
        WriteRgb(data, 8, z2);
        WriteRgb(data, 11, z3);
        WriteRgb(data, 14, z4);

        data[18] = effect == RgbKeyboardEffect.WaveLeft ? (byte)0x01 : (byte)0x00;
        data[19] = effect == RgbKeyboardEffect.WaveRight ? (byte)0x01 : (byte)0x00;
        return data;
    }

    private static void WriteRgb(byte[] buffer, int offset, string hex)
    {
        var clean = hex.TrimStart('#');
        if (clean.Length == 6 &&
            byte.TryParse(clean[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
            byte.TryParse(clean[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
            byte.TryParse(clean[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
        {
            buffer[offset] = r;
            buffer[offset + 1] = g;
            buffer[offset + 2] = b;
        }
    }

    private static List<string> FindLenovoRgbHidrawDevices()
    {
        var result = new List<string>();
        if (!Directory.Exists("/sys/class/hidraw")) return result;
        foreach (var dir in Directory.GetDirectories("/sys/class/hidraw"))
        {
            var uevent = Path.Combine(dir, "device", "uevent");
            if (!File.Exists(uevent)) continue;
            var text = File.ReadAllText(uevent);
            if (text.Contains("0000048D", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("000017EF", StringComparison.OrdinalIgnoreCase))
            {
                var devName = Path.GetFileName(dir);
                var devPath = $"/dev/{devName}";
                if (File.Exists(devPath)) result.Add(devPath);
            }
        }
        return result;
    }
}
