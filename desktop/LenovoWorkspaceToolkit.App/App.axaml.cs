using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using LenovoWorkspaceToolkit.App.ViewModels;
using LenovoWorkspaceToolkit.App.Views;
using LenovoWorkspaceToolkit.Core.Models;
using LenovoWorkspaceToolkit.Core.Services;

namespace LenovoWorkspaceToolkit.App;

public partial class App : Application
{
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

            desktop.MainWindow = new MainWindow { DataContext = vm };
            desktop.ShutdownRequested += (_, _) =>
            {
                automationEngine.Dispose();
                WorkspaceLogger.Info("App", "Lenovo Workspace Toolkit shutdown complete.");
            };
        }

        base.OnFrameworkInitializationCompleted();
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
