using System.Diagnostics;
using System.Runtime.InteropServices;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Lib.Macro;

/// <summary>
/// Cross-platform macro recorder &amp; playback engine (ported from LenovoLegionToolkit.Lib.Macro).
/// </summary>
public sealed class MacroEngine
{
    public bool IsEnabled { get; set; }
    public bool IsRecording { get; private set; }
    public string ActiveNumpadKey { get; private set; } = "0";

    private readonly Dictionary<string, List<string>> _recordedSequences = new();

    public void StartRecording(string numpadKey)
    {
        ActiveNumpadKey = numpadKey;
        IsRecording = true;
        _recordedSequences[numpadKey] = new List<string>();
        WorkspaceLogger.Info("Macro", $"Started recording macro for Numpad {numpadKey}.");
    }

    public void StopRecording()
    {
        IsRecording = false;
        WorkspaceLogger.Info("Macro", $"Stopped recording macro for Numpad {ActiveNumpadKey}.");
    }

    public void RecordKey(string keyName)
    {
        if (!IsRecording) return;
        if (!_recordedSequences.TryGetValue(ActiveNumpadKey, out var list))
        {
            list = new List<string>();
            _recordedSequences[ActiveNumpadKey] = list;
        }
        list.Add(keyName);
    }

    public async Task PlayAsync(string numpadKey, bool ignoreDelays = false)
    {
        if (!IsEnabled) return;
        if (!_recordedSequences.TryGetValue(numpadKey, out var keys) || keys.Count == 0)
        {
            WorkspaceLogger.Warn("Macro", $"No recorded macro for Numpad {numpadKey}.");
            return;
        }

        WorkspaceLogger.Info("Macro", $"Playing macro for Numpad {numpadKey} ({keys.Count} steps).");
        foreach (var key in keys)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                TryRunKeyTool("xdotool", $"key {key}");
            }
            if (!ignoreDelays)
                await Task.Delay(35);
        }
    }

    private static void TryRunKeyTool(string tool, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = tool,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            p?.WaitForExit(1000);
        }
        catch { }
    }
}
