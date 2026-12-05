using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LenovoWorkspaceToolkit.Avalonia.Views;

public partial class OverclockWindow : Window
{
    public OverclockWindow() => InitializeComponent();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
