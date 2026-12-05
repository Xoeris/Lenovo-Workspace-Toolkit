using LenovoWorkspaceToolkit.Lib.Models;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Lib.Automation;

/// <summary>
/// Live background automation pipeline engine (ported from LenovoLegionToolkit.Lib.Automation).
/// Monitors AC adapter and battery state transitions and executes matching AutomationRules top-to-bottom.
/// </summary>
public sealed class AutomationEngine : IDisposable
{
    private readonly ILegionHardwareService _hardware;
    private readonly SettingsService _settings;
    private CancellationTokenSource? _cts;
    private bool? _lastAcConnected;
    private int _lastBatteryPercent = -1;

    public bool IsEnabled { get; set; } = true;
    public event Action<string, string>? RuleExecuted;

    public AutomationEngine(ILegionHardwareService hardware, SettingsService settings)
    {
        _hardware = hardware;
        _settings = settings;
    }

    public void Start()
    {
        if (_cts != null) return;
        _cts = new CancellationTokenSource();
        _ = RunLoopAsync(_cts.Token);
        WorkspaceLogger.Info("Automation", "Background AutomationEngine started.");
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (!IsEnabled) continue;

                var bat = await _hardware.GetBatteryInformationAsync();

                if (_lastAcConnected.HasValue && _lastAcConnected.Value != bat.IsAcConnected)
                {
                    var trigger = bat.IsAcConnected ? "AC Connected" : "AC Disconnected";
                    await EvaluateTriggerAsync(trigger);
                }

                if (_lastBatteryPercent > 20 && bat.Percentage <= 20 && !bat.IsAcConnected)
                {
                    await EvaluateTriggerAsync("Low Battery");
                }

                _lastAcConnected = bat.IsAcConnected;
                _lastBatteryPercent = bat.Percentage;
            }
        }
        catch (OperationCanceledException) { }
    }

    public async Task EvaluateTriggerAsync(string triggerName)
    {
        WorkspaceLogger.Info("Automation", $"Evaluating trigger: {triggerName}");
        foreach (var rule in _settings.Current.AutomationRules.Where(r => r.IsEnabled))
        {
            if (!rule.Trigger.Contains(triggerName, StringComparison.OrdinalIgnoreCase))
                continue;

            await ExecuteActionAsync(rule);
        }
    }

    private async Task ExecuteActionAsync(AutomationRule rule)
    {
        var act = rule.Action.ToLowerInvariant();
        if (act.Contains("performance"))
            await _hardware.SetPowerModeAsync(PowerMode.Performance);
        else if (act.Contains("quiet"))
            await _hardware.SetPowerModeAsync(PowerMode.Quiet);
        else if (act.Contains("balance"))
            await _hardware.SetPowerModeAsync(PowerMode.Balance);
        else if (act.Contains("conservation"))
            await _hardware.SetBatteryModeAsync(BatteryMode.Conservation);
        else if (act.Contains("rapid"))
            await _hardware.SetBatteryModeAsync(BatteryMode.RapidCharge);

        WorkspaceLogger.Info("Automation", $"Executed rule '{rule.Name}' ({rule.Action}).");
        RuleExecuted?.Invoke("Automation Triggered", $"{rule.Name}: {rule.Action}");
    }

    public void Dispose() => Stop();
}
