using Avalonia.Controls;
using Avalonia.Interactivity;
using LenovoWorkspaceToolkit.Core.Models;

namespace LenovoWorkspaceToolkit.App.Views;

public partial class DeviceInformationWindow : Window
{
    public DeviceInformationWindow() => InitializeComponent();

    public DeviceInformationWindow(DeviceInfo info) : this()
    {
        VendorText.Text = info.Vendor;
        ModelText.Text = info.Model;
        BiosText.Text = info.BiosVersion;
        OsText.Text = info.OsDescription;
        SysfsText.Text = info.SysfsBasePath;
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
