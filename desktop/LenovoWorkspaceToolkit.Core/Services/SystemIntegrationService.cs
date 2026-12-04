using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LenovoWorkspaceToolkit.Core.Services;

/// <summary>
/// Manages OS-level integration: Linux XDG Autostart (.desktop), opening logs, and shell utilities.
/// </summary>
public class SystemIntegrationService
{
    private readonly string _autostartDesktopPath;

    public SystemIntegrationService()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _autostartDesktopPath = Path.Combine(home, ".config", "autostart", "lenovo-workspace-toolkit.desktop");
    }

    public bool SetAutostart(bool enabled)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            WorkspaceLogger.Info("Autostart", $"Autostart set to {enabled} (non-Linux host).");
            return true;
        }

        try
        {
            if (enabled)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_autostartDesktopPath)!);
                var exePath = Environment.ProcessPath ?? "LenovoWorkspaceToolkit";
                var content = $"""
                    [Desktop Entry]
                    Type=Application
                    Name=Lenovo Workspace Toolkit
                    Comment=Lenovo Legion & LOQ Control Center
                    Exec="{exePath}"
                    Terminal=false
                    Categories=Utility;System;
                    X-GNOME-Autostart-enabled=true
                    """;
                File.WriteAllText(_autostartDesktopPath, content);
                WorkspaceLogger.Info("Autostart", $"Created XDG autostart entry at {_autostartDesktopPath}");
            }
            else if (File.Exists(_autostartDesktopPath))
            {
                File.Delete(_autostartDesktopPath);
                WorkspaceLogger.Info("Autostart", "Removed XDG autostart entry.");
            }
            return true;
        }
        catch (Exception ex)
        {
            WorkspaceLogger.Error("Autostart", "Failed to update autostart.", ex);
            return false;
        }
    }

    public void OpenLogFile()
    {
        try
        {
            if (!File.Exists(WorkspaceLogger.LogFilePath))
                WorkspaceLogger.Info("System", "Log initialized.");

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                Process.Start(new ProcessStartInfo("xdg-open", WorkspaceLogger.LogFilePath) { UseShellExecute = false });
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start(new ProcessStartInfo(WorkspaceLogger.LogFilePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            WorkspaceLogger.Error("System", "Failed to open log file.", ex);
        }
    }
}
