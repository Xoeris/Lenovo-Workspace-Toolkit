using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LenovoWorkspaceToolkit.Lib.Services;

namespace LenovoWorkspaceToolkit.Avalonia.Views;

public partial class DiscreteGpuWindow : Window
{
    private readonly DiscreteGpuService _gpu = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _loading = true;

    public DiscreteGpuWindow()
    {
        InitializeComponent();
        KeepAwakeToggle.IsChecked = _gpu.KeepAwake;
        KeepAwakeToggle.IsEnabled = _gpu.IsPresent;
        _loading = false;
        _timer.Tick += (_, _) => Refresh();
        Opened += (_, _) => { Refresh(); _timer.Start(); };
        Closed += (_, _) => _timer.Stop();
    }

    private void Refresh()
    {
        if (!_gpu.IsPresent)
        {
            StatusCard.Subtitle = "No NVIDIA discrete GPU found.";
            ProcessList.ItemsSource = null;
            NoProcessesText.IsVisible = true;
            return;
        }

        var processes = _gpu.GetProcesses();
        var status = _gpu.RuntimeStatus;
        StatusCard.Subtitle = $"Runtime power state: {status}. {processes.Count} process(es) using the dGPU.";
        ProcessList.ItemsSource = processes;
        NoProcessesText.IsVisible = processes.Count == 0;
    }

    private async void ForceKill_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.Tag is not int pid) return;
        var proc = _gpu.GetProcesses().FirstOrDefault(p => p.Pid == pid);
        if (proc == null) { Refresh(); return; }

        // Killing loses that app's unsaved work, so ask first.
        var confirm = new Window
        {
            Title = "Force Kill Process",
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Background,
            CanResize = false,
        };
        var yes = new Button { Content = "Force Kill", Classes = { "accent" } };
        var no = new Button { Content = "Cancel" };
        bool kill = false;
        yes.Click += (_, _) => { kill = true; confirm.Close(); };
        no.Click += (_, _) => confirm.Close();
        confirm.Content = new StackPanel
        {
            Margin = new global::Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = $"Force kill {proc.Name} (PID {proc.Pid})? Unsaved work in it will be lost.", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
                new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right, Spacing = 8, Children = { no, yes } },
            },
        };
        await confirm.ShowDialog(this);
        if (!kill) return;

        _gpu.KillProcess(pid);
        await Task.Delay(500);
        Refresh();
    }

    private void KeepAwake_Changed(object? sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var want = KeepAwakeToggle.IsChecked == true;
        if (!_gpu.SetKeepAwake(want))
        {
            // Writing power/control needs root; show the real state again instead of a setting that did not apply.
            _loading = true;
            KeepAwakeToggle.IsChecked = _gpu.KeepAwake;
            _loading = false;
        }
        Refresh();
    }

    private void Interval_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (IntervalCombo?.SelectedItem is ComboBoxItem { Tag: string s } && int.TryParse(s, out var seconds))
            _timer.Interval = TimeSpan.FromSeconds(seconds);
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
