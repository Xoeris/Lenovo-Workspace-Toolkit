using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LenovoWorkspaceToolkit.Avalonia.ViewModels;
using XIME.Animation;

namespace LenovoWorkspaceToolkit.Avalonia.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _vm;
    private SmoothScrollController? _smoothScroll;

    public MainWindow()
    {
        InitializeComponent();
        if (PageScrollViewer != null)
            _smoothScroll = SmoothScrollController.Attach(PageScrollViewer);
        DataContextChanged += OnDataContextChanged;
        Closing += OnWindowClosing;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_vm != null)
        {
            _vm.PropertyChanged -= OnViewModelPropertyChanged;
            _vm.SettingsVm.WindowPreferencesChanged -= ApplyWindowPreferences;
        }

        _vm = DataContext as MainWindowViewModel;
        if (_vm != null)
        {
            _vm.PropertyChanged += OnViewModelPropertyChanged;
            _vm.SettingsVm.WindowPreferencesChanged += ApplyWindowPreferences;
            ApplyWindowPreferences();
        }
    }

    private void ApplyWindowPreferences()
    {
        if (_vm == null) return;
        var s = _vm.SettingsVm;

        CanResize = !s.LockWindowSize;
        Topmost = s.PinToTop;

        TransparencyLevelHint = s.SelectedBackdrop switch
        {
            "Mica" => new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.None },
            "Acrylic" => new[] { WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Blur, WindowTransparencyLevel.None },
            _ => new[] { WindowTransparencyLevel.None }
        };

        if (PageContentHost != null)
        {
            PageContentHost.Margin = s.CompactMode
                ? new Thickness(12, 6, 12, 32)
                : new Thickness(24, 10, 24, 48);
        }
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_vm?.SettingsVm.MinimizeOnClose == true)
        {
            e.Cancel = true;
            WindowState = WindowState.Minimized;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.CurrentPage))
        {
            _smoothScroll?.ResetToTop();
            PageScrollViewer?.ScrollToHome();
            if (PageContentHost != null)
            {
                MotionAnimator.AnimatePageEntrance(PageContentHost, slideDistanceY: 16.0, durationMs: 260);
            }
        }
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    private void TitleBar_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!CanResize) return;
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Minimize_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object? sender, RoutedEventArgs e)
    {
        if (!CanResize) return;
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private async void DeviceBadge_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm == null) return;
        var dialog = new DeviceInformationWindow(_vm.DeviceInfo);
        await dialog.ShowDialog(this);
    }
}
