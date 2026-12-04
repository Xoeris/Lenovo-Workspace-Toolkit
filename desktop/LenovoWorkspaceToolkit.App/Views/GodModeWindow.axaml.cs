using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LenovoWorkspaceToolkit.App.Views;

public partial class GodModeWindow : Window
{
    public GodModeWindow() => InitializeComponent();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
