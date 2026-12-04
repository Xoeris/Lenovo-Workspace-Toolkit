namespace LenovoWorkspaceToolkit.Core.Services;

public static class WorkspaceLogger
{
    private static readonly object Sync = new();
    private static DateTime _lastActionTime = DateTime.UtcNow;
    public static string LogFilePath { get; }

    static WorkspaceLogger()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LenovoWorkspaceToolkit",
            "logs");
        Directory.CreateDirectory(dir);
        LogFilePath = Path.Combine(dir, "workspace.log");
    }

    public static void Info(string category, string message) => Write("INFO", category, message);
    public static void Warn(string category, string message) => Write("WARN", category, message);
    public static void Error(string category, string message, Exception? ex = null)
        => Write("ERROR", category, ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

    public static void LogAction(string control, string detail)
    {
        var now = DateTime.UtcNow;
        long deltaMs = (long)(now - _lastActionTime).TotalMilliseconds;
        _lastActionTime = now;
        Write("UI", control, $"{detail} (+{deltaMs} ms since last action)");
    }

    public static void LogSysfsWrite(string path, string value, bool ok, string? readback, long elapsedMs)
    {
        Write("SYSFS", ok ? "WRITE_OK" : "WRITE_FAIL",
            $"{path} <= '{value}' | readback='{readback ?? "N/A"}' | {elapsedMs}ms");
    }

    private static void Write(string level, string category, string message)
    {
        try
        {
            lock (Sync)
            {
                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] [{category}] {message}{Environment.NewLine}";
                File.AppendAllText(LogFilePath, line);
            }
        }
        catch { }
    }
}
