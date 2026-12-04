using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ArcPower;

sealed class HwSpec
{
    public string Cpu = "", Vendor = "", Layout = "", Gpu = "", GpuDriver = "";
    public int Logical, Cores, BaseMhz = 2000, SliderMax = 5200;
    public int[] ClassCores = Array.Empty<int>();   // число ядер по классам эффективности, от слабого к сильному
    public bool Hybrid, HasBattery, IntelCpu, IntelGpu;
    public long RamMb;
}

/// <summary>Что за ноутбук: процессор, гибридная топология, базовая частота, графика. От этого зависят значения профилей.</summary>
static class Hardware
{
    static HwSpec? _cur;
    public static HwSpec Current => _cur ??= Detect();

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetLogicalProcessorInformationEx(int relationship, IntPtr buffer, ref uint length);

    static HwSpec Detect()
    {
        var h = new HwSpec();
        const string cp = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0";
        h.Cpu = (Registry.GetValue(cp, "ProcessorNameString", "")?.ToString() ?? "").Trim();
        h.Vendor = Registry.GetValue(cp, "VendorIdentifier", "")?.ToString() ?? "";
        h.IntelCpu = h.Vendor.Contains("Intel", StringComparison.OrdinalIgnoreCase);
        var mhz = Registry.GetValue(cp, "~MHz", 0);
        if (mhz != null && int.TryParse(mhz.ToString(), out var m) && m >= 800) h.BaseMhz = m;
        h.Logical = Environment.ProcessorCount;
        try { Topology(h); } catch (Exception ex) { Log.Error("hw", ex); }
        if (h.Cores == 0) { h.Cores = h.Logical; h.Layout = $"ядер {h.Cores}"; }
        h.SliderMax = Math.Max(5200, (int)(Math.Round(h.BaseMhz * 2.4 / 100.0) * 100));
        try { h.HasBattery = !SystemInformation.PowerStatus.BatteryChargeStatus.HasFlag(BatteryChargeStatus.NoSystemBattery); } catch { h.HasBattery = true; }
        h.RamMb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1048576;
        try { Gpu(h); } catch (Exception ex) { Log.Error("hw-gpu", ex); }
        Log.Info("hw", $"{h.Cpu}; {h.Layout}; база {h.BaseMhz} МГц; гибрид={h.Hybrid}; GPU={h.Gpu} {h.GpuDriver}; батарея={h.HasBattery}");
        return h;
    }

    static void Topology(HwSpec h)
    {
        uint len = 0;
        GetLogicalProcessorInformationEx(0, IntPtr.Zero, ref len); // RelationProcessorCore
        if (len == 0) return;
        var p = Marshal.AllocHGlobal((int)len);
        try
        {
            if (!GetLogicalProcessorInformationEx(0, p, ref len)) return;
            var cores = new SortedDictionary<int, int>();
            int total = 0, off = 0;
            while (off < (int)len)
            {
                int rel = Marshal.ReadInt32(p, off), size = Marshal.ReadInt32(p, off + 4);
                if (size <= 0) break;
                if (rel == 0)
                {
                    int eff = Marshal.ReadByte(p, off + 9); // EfficiencyClass: больше — производительнее
                    cores.TryGetValue(eff, out var cnt);
                    cores[eff] = cnt + 1;
                    total++;
                }
                off += size;
            }
            h.Cores = total;
            h.ClassCores = cores.Values.ToArray();
            h.Hybrid = cores.Count > 1;
            var c = h.ClassCores;
            string mix = c.Length switch
            {
                1 => $"{c[0]} ядер",
                2 => $"{c[1]}P + {c[0]}E",
                3 => $"{c[2]}P + {c[1]}E + {c[0]}LP-E",
                _ => string.Join(" + ", c.Reverse())
            };
            h.Layout = c.Length > 1 ? $"{mix} · потоков {h.Logical}" : $"ядер {total} · потоков {h.Logical}";
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    static void Gpu(HwSpec h)
    {
        using var s = new ManagementObjectSearcher("SELECT Name, DriverVersion FROM Win32_VideoController");
        foreach (ManagementObject o in s.Get())
        {
            using (o)
            {
                var n = o["Name"]?.ToString() ?? "";
                var d = o["DriverVersion"]?.ToString() ?? "";
                bool intel = n.Contains("Intel", StringComparison.OrdinalIgnoreCase);
                if (h.Gpu == "" || (intel && !h.IntelGpu)) { h.Gpu = n; h.GpuDriver = d; h.IntelGpu = intel; }
            }
        }
    }
}
