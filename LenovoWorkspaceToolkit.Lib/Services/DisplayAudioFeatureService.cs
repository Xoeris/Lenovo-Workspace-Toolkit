using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace LenovoWorkspaceToolkit.Lib.Services;

/// <summary>
/// Cross-platform Display (refresh rate / DPMS monitor off) and Audio (microphone mute) features.
/// </summary>
public class DisplayAudioFeatureService
{
    public List<int> GetAvailableRefreshRates()
    {
        var rates = new SortedSet<int>();
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            try
            {
                using var p = Process.Start(new ProcessStartInfo
                {
                    FileName = "xrandr",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                });
                var output = p?.StandardOutput.ReadToEnd() ?? "";
                p?.WaitForExit(1500);

                // Only the active resolution's row: Xwayland also lists scaled fake modes at odd rates (161.83, 163.69...).
                var active = output.Split('\n').FirstOrDefault(l => l.Contains('*')) ?? "";
                foreach (Match m in Regex.Matches(active, @"(\d{2,3}\.\d{2})"))
                {
                    var hz = (int)Math.Round(double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture));
                    if (hz is >= 48 and <= 360) rates.Add(hz);
                }
            }
            catch { }
        }

        if (rates.Count == 0)
        {
            rates.Add(60);
            rates.Add(144);
        }
        return rates.ToList();
    }

    public bool SetRefreshRate(int hz)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return false;
        WorkspaceLogger.Info("Display", $"Switching display refresh rate to {hz} Hz.");
        return RunProcess("xrandr", $"--rate {hz}")
               || RunProcess("wlr-randr", $"--output eDP-1 --mode 2560x1600@{hz}Hz")
               || RunProcess("wlr-randr", $"--output eDP-1 --mode 1920x1200@{hz}Hz");
    }

    public bool TurnOffMonitors()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return false;
        WorkspaceLogger.Info("Display", "Requesting DPMS monitor off via xset.");
        return RunProcess("xset", "dpms force off");
    }

    public bool SetMicrophoneMute(bool muted)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return false;
        var state = muted ? "1" : "0";
        WorkspaceLogger.Info("Audio", $"Setting default microphone mute={muted}");
        return RunProcess("pactl", $"set-source-mute @DEFAULT_SOURCE@ {state}")
               || RunProcess("amixer", $"set Capture {(muted ? "nocap" : "cap")}");
    }

    private static bool RunProcess(string fileName, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            p?.WaitForExit(1500);
            return p != null && p.ExitCode == 0;
        }
        catch { return false; }
    }
}
