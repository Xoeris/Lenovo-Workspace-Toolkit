using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LenovoWorkspaceToolkit.Core.Services;

/// <summary>
/// Manages Software Control (Windows Vantage/Hotkeys or Linux conflicting services) and CLI PATH installation.
/// </summary>
public class SoftwareAndCliService
{
    public bool SetCliInPath(bool enabled)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            WorkspaceLogger.Info("CLI", $"CLI PATH toggle set to {enabled} (Windows).");
            return true;
        }

        try
        {
            var localBin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin");
            var linkPath = Path.Combine(localBin, "lwt");

            if (enabled)
            {
                Directory.CreateDirectory(localBin);
                var cliExe = FindCliBinary();
                if (File.Exists(linkPath)) File.Delete(linkPath);
                if (cliExe != null)
                {
                    File.CreateSymbolicLink(linkPath, cliExe);
                    WorkspaceLogger.Info("CLI", $"Linked {linkPath} -> {cliExe}");
                    return true;
                }
                WorkspaceLogger.Warn("CLI", "CLI binary 'lwt' not found next to app.");
                return false;
            }

            if (File.Exists(linkPath)) File.Delete(linkPath);
            WorkspaceLogger.Info("CLI", "Removed ~/.local/bin/lwt symlink.");
            return true;
        }
        catch (Exception ex)
        {
            WorkspaceLogger.Error("CLI", "Failed updating CLI PATH symlink.", ex);
            return false;
        }
    }

    public bool SetServiceDisabled(string serviceName, bool disabled)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var mode = disabled ? "disabled" : "auto";
            return Run("sc", $"config \"{serviceName}\" start= {mode}");
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            var action = disabled ? "stop" : "start";
            return Run("systemctl", $"{action} {serviceName}");
        }
        return false;
    }

    private static string? FindCliBinary()
    {
        var baseDir = AppContext.BaseDirectory;
        var sibling = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "LenovoWorkspaceToolkit.CLI", "bin", "Debug", "net8.0", "lwt"));
        if (File.Exists(sibling)) return sibling;
        var local = Path.Combine(baseDir, "lwt");
        return File.Exists(local) ? local : null;
    }

    private static bool Run(string file, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = file,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            p?.WaitForExit(2000);
            return p != null && p.ExitCode == 0;
        }
        catch { return false; }
    }
}
