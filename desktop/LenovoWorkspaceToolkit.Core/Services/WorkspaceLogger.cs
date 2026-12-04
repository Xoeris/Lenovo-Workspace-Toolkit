namespace LenovoWorkspaceToolkit.Core.Services;

public static class WorkspaceLogger
{
    private static readonly object Sync = new();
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
