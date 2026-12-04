using System.Diagnostics;
using System.Management;
using System.Text;

namespace ArcPower;

sealed class Basic
{
    public double? Cpu, Mhz, Gpu, BatW, CpuW, IaW, GtW, CpuTemp;
    public bool Charging;
}

/// <summary>Метрики только средствами Windows: счётчики производительности, WMI, Energy Meter (RAPL), Thermal Zone.</summary>
sealed class Telemetry : IDisposable
{
    PerformanceCounter? _util, _perf, _freq;
    readonly Dictionary<string, PerformanceCounter> _gpu = new();
    readonly List<(string Name, PerformanceCounter C)> _em = new();
    readonly List<(string Name, PerformanceCounter C)> _tz = new();
    DateTime _gpuRefresh = DateTime.MinValue;
    ManagementObjectSearcher? _bat;
    bool _rawLogged;

    /// <summary>Что нашли в системе (уходит в arc-debug.txt).</summary>
    public static string Notes { get; private set; } = "";

    public Telemetry()
    {
        try { _util = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total"); _util.NextValue(); } catch { _util = null; }
        try { _perf = new PerformanceCounter("Processor Information", "% Processor Performance", "_Total"); _perf.NextValue(); } catch { _perf = null; }
        try { _freq = new PerformanceCounter("Processor Information", "Processor Frequency", "_Total"); _freq.NextValue(); } catch { _freq = null; }
        try { _bat = new ManagementObjectSearcher(@"root\WMI", "SELECT Charging, Discharging, ChargeRate, DischargeRate FROM BatteryStatus"); } catch { _bat = null; }

        var sb = new StringBuilder();
        try
        {
            if (PerformanceCounterCategory.Exists("Energy Meter"))
                foreach (var inst in new PerformanceCounterCategory("Energy Meter").GetInstanceNames())
                {
                    sb.AppendLine("Energy Meter: " + inst);
                    try { var c = new PerformanceCounter("Energy Meter", "Power", inst, true); c.NextValue(); _em.Add((inst, c)); }
                    catch (Exception ex) { sb.AppendLine("  ошибка: " + ex.Message); }
                }
            else sb.AppendLine("Energy Meter: категории нет");
        }
        catch (Exception ex) { sb.AppendLine("Energy Meter: " + ex.Message); }
        try
        {
            if (PerformanceCounterCategory.Exists("Thermal Zone Information"))
                foreach (var inst in new PerformanceCounterCategory("Thermal Zone Information").GetInstanceNames())
                {
                    sb.AppendLine("Thermal Zone: " + inst);
                    try { var c = new PerformanceCounter("Thermal Zone Information", "Temperature", inst, true); c.NextValue(); _tz.Add((inst, c)); }
                    catch (Exception ex) { sb.AppendLine("  ошибка: " + ex.Message); }
                }
            else sb.AppendLine("Thermal Zone Information: категории нет");
        }
        catch (Exception ex) { sb.AppendLine("Thermal Zone: " + ex.Message); }
        Notes = sb.ToString();
    }

    static double MilliToW(double raw) => raw > 300 ? raw / 1000.0 : raw; // счётчик обычно в мВт

    public Basic Sample()
    {
        var b = new Basic();
        try { if (_util != null) b.Cpu = Math.Min(100, Math.Round(_util.NextValue())); } catch { }
        try { if (_perf != null && _freq != null) b.Mhz = Math.Round(_freq.NextValue() * _perf.NextValue() / 100.0); } catch { }
        try { b.Gpu = Gpu(); } catch { }
        try { (b.BatW, b.Charging) = Battery(); } catch { }

        try
        {
            var raws = new StringBuilder();
            foreach (var e in _em)
            {
                double raw = e.C.NextValue();
                raws.Append($"{e.Name}={raw:0.##}; ");
                double w = Math.Round(MilliToW(raw), 1);
                if (e.Name.EndsWith("PKG", StringComparison.OrdinalIgnoreCase)) b.CpuW = w;
                else if (e.Name.EndsWith("_CORE", StringComparison.OrdinalIgnoreCase)) b.IaW = w;
                else if (e.Name.EndsWith("GT", StringComparison.OrdinalIgnoreCase) || e.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase)) b.GtW = w;
            }
            if (!_rawLogged && _em.Count > 0) { _rawLogged = true; Notes += "Energy Meter raw (1-й замер): " + raws + "\n"; }
        }
        catch { }

        try
        {
            double? t = null;
            foreach (var z in _tz)
            {
                double c = z.C.NextValue() - 273.15; // Кельвины
                if (c > 15 && c < 115) t = Math.Max(t ?? 0, c);
            }
            if (t.HasValue) b.CpuTemp = Math.Round(t.Value);
        }
        catch { }
        return b;
    }

    double? Gpu()
    {
        if ((DateTime.UtcNow - _gpuRefresh).TotalSeconds > 10)
        {
            _gpuRefresh = DateTime.UtcNow;
            var names = new PerformanceCounterCategory("GPU Engine").GetInstanceNames()
                .Where(n => n.Contains("engtype_3D")).ToHashSet();
            foreach (var gone in _gpu.Keys.Where(k => !names.Contains(k)).ToList())
            {
                _gpu[gone].Dispose();
                _gpu.Remove(gone);
            }
            foreach (var n in names)
            {
                if (_gpu.ContainsKey(n)) continue;
                try { var c = new PerformanceCounter("GPU Engine", "Utilization Percentage", n, true); c.NextValue(); _gpu[n] = c; } catch { }
            }
        }
        if (_gpu.Count == 0) return null;
        double sum = 0;
        foreach (var kv in _gpu.ToList())
        {
            try { sum += kv.Value.NextValue(); }
            catch { kv.Value.Dispose(); _gpu.Remove(kv.Key); }
        }
        return Math.Min(100, Math.Round(sum));
    }

    (double?, bool) Battery()
    {
        if (_bat == null) return (null, false);
        using var col = _bat.Get();
        foreach (ManagementObject o in col)
        {
            using (o)
            {
                bool ch = o["Charging"] is true;
                bool di = o["Discharging"] is true;
                if (!ch && !di) return (0, false);
                double mw = Convert.ToDouble(ch ? o["ChargeRate"] : o["DischargeRate"]);
                return (Math.Round(mw / 1000.0, 1), ch);
            }
        }
        return (null, false);
    }

    public void Dispose()
    {
        _util?.Dispose(); _perf?.Dispose(); _freq?.Dispose();
        foreach (var c in _gpu.Values) c.Dispose();
        foreach (var e in _em) e.C.Dispose();
        foreach (var z in _tz) z.C.Dispose();
        _gpu.Clear();
        _bat?.Dispose();
    }
}
