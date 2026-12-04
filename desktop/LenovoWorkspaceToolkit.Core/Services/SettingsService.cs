using System.Text.Json;
using LenovoWorkspaceToolkit.Core.Models;

namespace LenovoWorkspaceToolkit.Core.Services;

public class SettingsService
{
    private readonly string _settingsPath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public AppSettings Current { get; private set; }

    public SettingsService()
    {
        var configRoot = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(configRoot, "LenovoWorkspaceToolkit");
        Directory.CreateDirectory(dir);
        _settingsPath = Path.Combine(dir, "settings.json");
        Current = Load();
    }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded != null) return loaded;
            }
        }
        catch { }

        return CreateDefaults();
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch { }
    }

    private static AppSettings CreateDefaults() => new()
    {
        AutomationRules = new List<AutomationRule>
        {
            new() { Name = "Gaming on AC", Trigger = "AC Connected", Action = "Power Mode -> Performance", IsEnabled = true },
            new() { Name = "Battery Saver", Trigger = "AC Disconnected", Action = "Power Mode -> Quiet", IsEnabled = true }
        },
        Macros = new List<MacroSequence>
        {
            new() { Name = "Quick Performance Toggle", Shortcut = "Ctrl+Alt+P", StepsSummary = "Switch Power Mode -> Performance -> Notify", IsEnabled = true }
        }
    };
}
