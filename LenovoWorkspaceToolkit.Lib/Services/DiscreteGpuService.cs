using System.Diagnostics;

namespace LenovoWorkspaceToolkit.Lib.Services;

/// <summary>A process holding one of the NVIDIA device nodes open, which keeps the dGPU powered.</summary>
public record DiscreteGpuProcess(int Pid, string Name, string CommandLine);

/// <summary>
/// Linux side of LLT's Discrete GPU Management window. Everything here reads sysfs and /proc only,
/// so polling never wakes a suspended dGPU (nvidia-smi would).
/// </summary>
public class DiscreteGpuService
{
    private const string PciDevices = "/sys/bus/pci/devices";

    /// <summary>The NVIDIA display controller's sysfs folder, or null when there is none.</summary>
    public string? DevicePath { get; } = FindNvidiaGpu();

    public bool IsPresent => DevicePath != null;

    /// <summary>"active" or "suspended" (or another kernel runtime-PM state).</summary>
    public string RuntimeStatus => Read("power/runtime_status") ?? "unknown";

    /// <summary>PCI runtime power control "on" keeps the dGPU awake; "auto" lets it suspend when idle.</summary>
    public bool KeepAwake => Read("power/control") == "on";

    public bool SetKeepAwake(bool on)
    {
        if (DevicePath == null) return false;
        try
        {
            File.WriteAllText(Path.Combine(DevicePath, "power/control"), on ? "on" : "auto");
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            WorkspaceLogger.LogAction("DiscreteGpu", $"power/control write failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Processes with /dev/nvidia* open. Without root, other users' processes cannot be inspected and are left out.
    /// </summary>
    public IReadOnlyList<DiscreteGpuProcess> GetProcesses()
    {
        var result = new List<DiscreteGpuProcess>();
        foreach (var dir in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(dir), out var pid) || pid == Environment.ProcessId) continue;
            if (!UsesNvidiaDevice(Path.Combine(dir, "fd"))) continue;
            var rawCmd = ReadProc(dir, "cmdline") ?? "";
            var cmd = rawCmd.Replace('\0', ' ').Trim();
            // comm is cut at 15 characters; the program's file name from argv[0] is the full name.
            var exe = Path.GetFileName(rawCmd.Split('\0')[0]);
            var name = string.IsNullOrEmpty(exe) ? ReadProc(dir, "comm") ?? pid.ToString() : exe;
            result.Add(new DiscreteGpuProcess(pid, name, cmd));
        }
        return result.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public bool KillProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            WorkspaceLogger.LogAction("DiscreteGpu", $"kill {pid} failed: {ex.Message}");
            return false;
        }
    }

    private static bool UsesNvidiaDevice(string fdDir)
    {
        try
        {
            foreach (var fd in Directory.EnumerateFileSystemEntries(fdDir))
            {
                var target = new FileInfo(fd).LinkTarget;
                if (target != null && target.StartsWith("/dev/nvidia", StringComparison.Ordinal)) return true;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { }
        return false;
    }

    private static string? FindNvidiaGpu()
    {
        if (!Directory.Exists(PciDevices)) return null;
        foreach (var dev in Directory.EnumerateDirectories(PciDevices))
        {
            var vendor = ReadFile(Path.Combine(dev, "vendor"));
            var cls = ReadFile(Path.Combine(dev, "class"));
            // 0x10de = NVIDIA, class 0x03xxxx = display controller (skips its HDMI audio function).
            if (vendor == "0x10de" && cls != null && cls.StartsWith("0x03", StringComparison.Ordinal)) return dev;
        }
        return null;
    }

    private string? Read(string relative) => DevicePath == null ? null : ReadFile(Path.Combine(DevicePath, relative));

    private static string? ReadProc(string dir, string file) => ReadFile(Path.Combine(dir, file));

    private static string? ReadFile(string path)
    {
        try { return File.ReadAllText(path).Trim(); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return null; }
    }
}
