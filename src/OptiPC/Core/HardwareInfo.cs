using System.IO;
using Microsoft.Win32;

namespace OptiPC.Core;

public enum GpuVendor { Nvidia, Amd, Intel, Otro }

public sealed record GpuInfo(string Name, GpuVendor Vendor);

/// <summary>
/// Detección de hardware leyendo el registro y APIs directas (sin WMI, sin lanzar procesos).
/// </summary>
public sealed class HardwareInfo
{
    public string Manufacturer { get; private init; } = "";
    public string Model { get; private init; } = "";
    public string Cpu { get; private init; } = "Desconocido";
    public double RamGb { get; private init; }
    public List<GpuInfo> Gpus { get; private init; } = new();
    public string WindowsName { get; private init; } = "";
    public int WindowsBuild { get; private init; }
    public string SystemDrive { get; private init; } = "C:\\";
    public double DiskTotalGb { get; private init; }
    public double DiskFreeGb { get; private init; }

    public bool IsWindows11 => WindowsBuild >= 22000;
    public bool HasNvidia => Gpus.Any(g => g.Vendor == GpuVendor.Nvidia);
    public bool HasAmdGpu => Gpus.Any(g => g.Vendor == GpuVendor.Amd);
    public bool HasIntelGpu => Gpus.Any(g => g.Vendor == GpuVendor.Intel);

    // Clase de dispositivo "Adaptadores de pantalla"
    private const string DisplayClassKey =
        @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    public static HardwareInfo Detect()
    {
        string bios = @"HARDWARE\DESCRIPTION\System\BIOS";
        int build = Environment.OSVersion.Version.Build;
        string edition = ReadHklm(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "EditionID") ?? "";
        string displayVersion = ReadHklm(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion") ?? "";

        string sysDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
        double total = 0, free = 0;
        try
        {
            var d = new DriveInfo(sysDrive);
            total = d.TotalSize / 1024.0 / 1024 / 1024;
            free = d.AvailableFreeSpace / 1024.0 / 1024 / 1024;
        }
        catch (Exception ex) { Log.Write("No se pudo leer el disco: " + ex.Message); }

        var info = new HardwareInfo
        {
            Manufacturer = ReadHklm(bios, "SystemManufacturer")?.Trim() ?? "",
            Model = ReadHklm(bios, "SystemProductName")?.Trim() ?? "",
            Cpu = ReadHklm(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString")?.Trim() ?? "Desconocido",
            RamGb = ReadRamGb(),
            Gpus = ReadGpus(),
            WindowsBuild = build,
            WindowsName = $"Windows {(build >= 22000 ? "11" : "10")} {edition} {displayVersion} (compilación {build})".Replace("  ", " "),
            SystemDrive = sysDrive,
            DiskTotalGb = total,
            DiskFreeGb = free,
        };

        Log.Write($"Hardware: {info.Manufacturer} {info.Model} | {info.Cpu} | {info.RamGb:0.#} GB RAM | " +
                  $"GPU: {string.Join(" + ", info.Gpus.Select(g => g.Name))} | {info.WindowsName} | " +
                  $"{info.SystemDrive} {info.DiskFreeGb:0} GB libres de {info.DiskTotalGb:0} GB");
        return info;
    }

    private static string? ReadHklm(string path, string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(path);
            return key?.GetValue(name)?.ToString();
        }
        catch { return null; }
    }

    private static double ReadRamGb()
    {
        var status = new NativeMethods.MEMORYSTATUSEX
        {
            dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>()
        };
        return NativeMethods.GlobalMemoryStatusEx(ref status)
            ? status.ullTotalPhys / 1024.0 / 1024 / 1024
            : 0;
    }

    private static List<GpuInfo> ReadGpus()
    {
        var list = new List<GpuInfo>();
        try
        {
            using var cls = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
            if (cls == null) return list;

            foreach (string sub in cls.GetSubKeyNames())
            {
                if (sub.Length != 4 || !sub.All(char.IsDigit)) continue; // 0000, 0001...
                try
                {
                    using var k = cls.OpenSubKey(sub);
                    string? id = k?.GetValue("MatchingDeviceId")?.ToString()?.ToLowerInvariant();
                    string? name = k?.GetValue("DriverDesc")?.ToString();
                    // Solo gráficas físicas PCI (descarta adaptadores virtuales / de escritorio remoto).
                    if (id == null || name == null || !id.StartsWith("pci\\ven_")) continue;

                    GpuVendor vendor = id switch
                    {
                        _ when id.Contains("ven_10de") => GpuVendor.Nvidia,
                        _ when id.Contains("ven_1002") || id.Contains("ven_1022") => GpuVendor.Amd,
                        _ when id.Contains("ven_8086") => GpuVendor.Intel,
                        _ => GpuVendor.Otro,
                    };
                    if (!list.Any(g => g.Name == name)) list.Add(new GpuInfo(name, vendor));
                }
                catch { /* subclave sin permiso de lectura: se ignora */ }
            }
        }
        catch (Exception ex) { Log.Write("No se pudieron leer las gráficas: " + ex.Message); }
        return list;
    }
}
