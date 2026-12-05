using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LenovoWorkspaceToolkit.Lib.Models;
using LenovoWorkspaceToolkit.Lib.Automation;
using LenovoWorkspaceToolkit.Lib.Macro;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Avalonia.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly ILegionHardwareService _hardware;
    private readonly SettingsService _settings;
    private readonly SystemIntegrationService _system;
    private readonly AutomationEngine _automationEngine;
    private readonly Action<AppThemeMode> _applyTheme;

    [ObservableProperty] private string _selectedPageTag = "dashboard";
    [ObservableProperty] private object? _currentPage;
    [ObservableProperty] private string _windowTitleText = "Lenovo Workspace Toolkit 1.0.0";
    [ObservableProperty] private string _deviceBadgeText = "Lenovo";
    [ObservableProperty] private string _kernelStatusBanner = string.Empty;
    [ObservableProperty] private bool _showKernelBanner;
    [ObservableProperty] private bool _isSnackbarVisible;
    [ObservableProperty] private string _snackbarTitle = string.Empty;
    [ObservableProperty] private string _snackbarMessage = string.Empty;

    public bool IsDashboardActive => SelectedPageTag == "dashboard";
    public bool IsKeyboardActive => SelectedPageTag == "keyboard";
    public bool IsBatteryActive => SelectedPageTag == "battery";
    public bool IsActionsActive => SelectedPageTag == "automation";
    public bool IsMacroActive => SelectedPageTag == "macro";
    public bool IsDownloadsActive => SelectedPageTag == "packages";
    public bool IsSettingsActive => SelectedPageTag == "settings";
    public bool IsDonateActive => SelectedPageTag == "donate";
    public bool IsAboutActive => SelectedPageTag == "about";

    public DeviceInfo DeviceInfo { get; }
    public DashboardViewModel DashboardVm { get; }
    public BatteryViewModel BatteryVm { get; }
    public KeyboardBacklightViewModel KeyboardVm { get; }
    public AutomationViewModel AutomationVm { get; }
    public MacroViewModel MacroVm { get; }
    public PackagesViewModel PackagesVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public DonateViewModel DonateVm { get; }
    public AboutViewModel AboutVm { get; }

    public MainWindowViewModel(
        ILegionHardwareService hardware,
        SettingsService settings,
        SystemIntegrationService system,
        AutomationEngine automationEngine,
        MacroEngine macroEngine,
        RgbKeyboardService rgbService,
        Action<AppThemeMode> applyTheme)
    {
        _hardware = hardware;
        _settings = settings;
        _system = system;
        _automationEngine = automationEngine;
        _applyTheme = applyTheme;

        _automationEngine.RuleExecuted += ShowSnackbar;
        _automationEngine.Start();

        var info = _hardware.GetDeviceInfo();
        DeviceInfo = info;
        DeviceBadgeText = string.IsNullOrWhiteSpace(info.Model) ? info.Vendor : info.Model;
        if (!info.IsLegionKernelModuleLoaded && !info.IsIdeapadAcpiLoaded)
        {
            ShowKernelBanner = true;
            KernelStatusBanner = "LenovoLegionLinux kernel module (legion_laptop) not detected — running with standard Linux sysfs / preview controls.";
        }

        DashboardVm = new DashboardViewModel(_hardware, ShowSnackbar);
        BatteryVm = new BatteryViewModel(_hardware, ShowSnackbar);
        KeyboardVm = new KeyboardBacklightViewModel(_hardware, ShowSnackbar);
        AutomationVm = new AutomationViewModel(_settings, ShowSnackbar);
        MacroVm = new MacroViewModel(_settings, ShowSnackbar);
        PackagesVm = new PackagesViewModel(_hardware);
        SettingsVm = new SettingsViewModel(_settings, _applyTheme, ShowSnackbar);
        DonateVm = new DonateViewModel();
        AboutVm = new AboutViewModel(info);

        Navigate("dashboard");
    }

    [RelayCommand]
    public void Navigate(string tag)
    {
        SelectedPageTag = tag;
        CurrentPage = tag switch
        {
            "dashboard" => DashboardVm,
            "battery" => BatteryVm,
            "keyboard" => KeyboardVm,
            "automation" => AutomationVm,
            "macro" => MacroVm,
            "packages" => PackagesVm,
            "settings" => SettingsVm,
            "donate" => DonateVm,
            "about" => AboutVm,
            _ => DashboardVm
        };

        OnPropertyChanged(nameof(IsDashboardActive));
        OnPropertyChanged(nameof(IsKeyboardActive));
        OnPropertyChanged(nameof(IsBatteryActive));
        OnPropertyChanged(nameof(IsActionsActive));
        OnPropertyChanged(nameof(IsMacroActive));
        OnPropertyChanged(nameof(IsDownloadsActive));
        OnPropertyChanged(nameof(IsSettingsActive));
        OnPropertyChanged(nameof(IsDonateActive));
        OnPropertyChanged(nameof(IsAboutActive));
    }

    [RelayCommand]
    public void ToggleTheme()
    {
        var next = _settings.Current.Theme == AppThemeMode.Dark ? AppThemeMode.Light : AppThemeMode.Dark;
        _settings.Current.Theme = next;
        _settings.Save();
        _applyTheme(next);
        SettingsVm.SyncFromSettings();
        ShowSnackbar("Theme Updated", $"Switched to {next} mode.");
    }

    [RelayCommand]
    public void OpenLog()
    {
        _system.OpenLogFile();
        ShowSnackbar("Logs", $"Opened {WorkspaceLogger.LogFilePath}");
    }

    public void ShowSnackbar(string title, string message)
    {
        Dispatcher.UIThread.Post(async () =>
        {
            SnackbarTitle = title;
            SnackbarMessage = message;
            IsSnackbarVisible = true;
            await Task.Delay(3000);
            IsSnackbarVisible = false;
        });
    }
}
