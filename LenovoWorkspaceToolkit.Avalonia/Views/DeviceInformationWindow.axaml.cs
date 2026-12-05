using Avalonia.Controls;
using Avalonia.Interactivity;
using LenovoWorkspaceToolkit.Lib.Models;

namespace LenovoWorkspaceToolkit.Avalonia.Views;

public partial class DeviceInformationWindow : Window
{
    public DeviceInformationWindow() => InitializeComponent();

    public DeviceInformationWindow(DeviceInfo info) : this()
    {
        static string Or(string v) => string.IsNullOrWhiteSpace(v) ? "Unknown" : v;
        ModelLargeText.Text = $"{info.Vendor} {info.Model}";
        VendorText.Text = Or(info.Vendor);
        ModelText.Text = Or(info.Model);
        MtmText.Text = Or(info.MachineType);
        BiosText.Text = string.IsNullOrWhiteSpace(info.BiosDate) ? info.BiosVersion : $"{info.BiosVersion} ({info.BiosDate})";
        OsText.Text = info.OsDescription;
        EcText.Text = Or(info.EcFirmware);
        DriversText.Text = $"legion_laptop {(info.IsLegionKernelModuleLoaded ? "loaded" : "not loaded")}, ideapad_acpi {(info.IsIdeapadAcpiLoaded ? "loaded" : "not loaded")}";
        SysfsText.Text = info.SysfsBasePath;
        CpuText.Text = Or(info.CpuName);
        GpuText.Text = Or(info.GpuName);
        RamText.Text = info.MemoryGb > 0 ? $"{info.MemoryGb:0.0} GB" : "Unknown";
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
