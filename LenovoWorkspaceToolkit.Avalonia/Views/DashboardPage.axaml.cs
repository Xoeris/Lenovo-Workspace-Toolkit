using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LenovoWorkspaceToolkit.Avalonia.Views;

public partial class DashboardPage : UserControl
{
    public DashboardPage()
    {
        InitializeComponent();
    }

    private async void OpenGodMode_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            var dialog = new GodModeWindow { DataContext = DataContext };
            await dialog.ShowDialog(owner);
        }
    }

    private async void OpenDiscreteGpu_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
            await new DiscreteGpuWindow().ShowDialog(owner);
    }

    private async void OpenOverclock_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            var dialog = new OverclockWindow();
            await dialog.ShowDialog(owner);
        }
    }
}
