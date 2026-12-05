using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using LenovoWorkspaceToolkit.Avalonia.ViewModels;
using LenovoWorkspaceToolkit.Avalonia.Views;
using LenovoWorkspaceToolkit.Lib.Models;
using LenovoWorkspaceToolkit.Lib.Automation;
using LenovoWorkspaceToolkit.Lib.Macro;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Avalonia;

public partial class App : Application
{
    private TrayIcon? _trayIcon;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        WorkspaceLogger.Info("App", "Starting Lenovo Workspace Toolkit...");

        var hardware = HardwareServiceFactory.Create();
        var settings = new SettingsService();
        var systemIntegration = new SystemIntegrationService();
        var automationEngine = new AutomationEngine(hardware, settings);
        var macroEngine = new MacroEngine();
        var rgbService = new RgbKeyboardService();

        ApplyTheme(settings.Current.Theme);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var vm = new MainWindowViewModel(
                hardware,
                settings,
                systemIntegration,
                automationEngine,
                macroEngine,
                rgbService,
                ApplyTheme);

            var mainWindow = new MainWindow { DataContext = vm };
            desktop.MainWindow = mainWindow;

            SetupTrayIcon(desktop, mainWindow, vm);

            desktop.ShutdownRequested += (_, _) =>
            {
                _trayIcon?.Dispose();
                automationEngine.Dispose();
                WorkspaceLogger.Info("App", "Lenovo Workspace Toolkit shutdown complete.");
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void SetupTrayIcon(IClassicDesktopStyleApplicationLifetime desktop, Window mainWindow, MainWindowViewModel vm)
    {
        try
        {
            var menu = new NativeMenu();

            var openItem = new NativeMenuItem("Open Lenovo Workspace Toolkit");
            openItem.Click += (_, _) =>
            {
                mainWindow.Show();
                mainWindow.WindowState = WindowState.Normal;
                mainWindow.Activate();
            };
            menu.Add(openItem);
            menu.Add(new NativeMenuItemSeparator());

            foreach (var mode in Enum.GetValues<PowerMode>())
            {
                var item = new NativeMenuItem($"Power Mode: {mode}");
                item.Click += (_, _) => vm.DashboardVm.SelectedPowerMode = mode;
                menu.Add(item);
            }

            menu.Add(new NativeMenuItemSeparator());
            var exitItem = new NativeMenuItem("Exit");
            exitItem.Click += (_, _) => desktop.Shutdown();
            menu.Add(exitItem);

            _trayIcon = new TrayIcon
            {
                ToolTipText = "Lenovo Workspace Toolkit",
                Menu = menu,
                IsVisible = true
            };
            _trayIcon.Clicked += (_, _) =>
            {
                mainWindow.Show();
                mainWindow.WindowState = WindowState.Normal;
                mainWindow.Activate();
            };
        }
        catch (Exception ex)
        {
            WorkspaceLogger.Warn("Tray", $"System tray unavailable: {ex.Message}");
        }
    }

    public void ApplyTheme(AppThemeMode mode)
    {
        RequestedThemeVariant = mode switch
        {
            AppThemeMode.Dark => ThemeVariant.Dark,
            AppThemeMode.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };
    }
}
