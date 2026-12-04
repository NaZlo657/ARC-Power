using System.Runtime.InteropServices;

namespace ArcPower;

sealed class Snapshot
{
    public DateTime Time = DateTime.Now;
    public double? Cpu, Mhz, Gpu, BatW;
    public bool Charging;
    public double? Fps, Low1, FrameMs;
    public string? FpsProc;
    public double? GMhz, GReq, GW, GTemp, CW, CT;
    public uint GThrottle;
    public bool GHasThr, ArcOk, HwOk;
    public List<HwReading> Hw = new();
    public double[] FpsHist = Array.Empty<double>();
}

/// <summary>Единый сборщик метрик раз в секунду. Работает только пока есть потребитель (окно, оверлей, запись).</summary>
sealed class Sampler : IDisposable
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

    readonly object _gate = new();
    System.Threading.Timer? _timer;
    Telemetry? _tel;
    FpsMonitor? _fps;
    ArcTelemetry _arc = new();
    readonly Queue<double> _hist = new();
    int _busy;
    bool _active;

    public Snapshot? Last { get; private set; }
    public string? FpsError => _fps?.Error;
    public ArcTelemetry Arc => _arc;
    public event Action<Snapshot>? Updated;

    /// <summary>Повторная инициализация чтения GPU (после сбоя или смены драйвера).</summary>
    public void ResetArc()
    {
        ArcTelemetry.ClearGuard();
        var old = _arc;
        _arc = new ArcTelemetry();
        old.Dispose();
    }

    public void SetActive(bool on)
    {
        lock (_gate)
        {
            if (on == _active) return;
            _active = on;
            if (on)
            {
                _tel ??= new Telemetry();
                _fps ??= new FpsMonitor();
                _fps.Start();
                _timer = new System.Threading.Timer(_ => Tick(), null, 0, 1000);
            }
            else
            {
                _timer?.Dispose();
                _timer = null;
                _fps?.Stop();
                _hist.Clear();
            }
        }
    }

    static int ForegroundPid()
    {
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero) return 0;
        GetWindowThreadProcessId(h, out var pid);
        return (int)pid;
    }

    void Tick()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var tel = _tel;
            if (tel == null || !_active) return;
            var b = tel.Sample();
            var s = new Snapshot { Cpu = b.Cpu, Mhz = b.Mhz, Gpu = b.Gpu, BatW = b.BatW, Charging = b.Charging, CW = b.CpuW, CT = b.CpuTemp };

            var arc = _arc;
            var a = ArcTelemetry.Enabled ? arc.Sample() : null;
            s.ArcOk = arc.Ok;
            if (a != null)
            {
                s.GMhz = a.Mhz; s.GReq = a.ReqMhz; s.GW = a.Watts; s.GTemp = a.Temp;
                s.GHasThr = a.HasThrottle; s.GThrottle = a.Throttle;
            }
            s.GW ??= b.GtW; // запасной вариант: RAPL-счётчик GT, если Windows его отдаёт

            var f = _fps?.Sample(ForegroundPid());
            if (f != null)
            {
                s.Fps = Math.Round(f.Fps, 1);
                s.Low1 = Math.Round(f.Low1, 1);
                s.FrameMs = Math.Round(f.FrameMs, 2);
                s.FpsProc = f.Proc;
            }
            _hist.Enqueue(s.Fps ?? 0);
            while (_hist.Count > 90) _hist.Dequeue();
            s.FpsHist = _hist.ToArray();

            // HWiNFO — необязательный дополнительный источник: заполняет только то, чего нет из драйвера и Windows
            var hw = HwInfo.Read();
            if (hw != null) { s.HwOk = true; s.Hw = hw; Derive(s); }

            Last = s;
            Updated?.Invoke(s);
        }
        catch (Exception ex) { Log.Error("sampler", ex); }
        finally { Volatile.Write(ref _busy, 0); }
    }

    static bool Has(string s, string t) => s.Contains(t, StringComparison.OrdinalIgnoreCase);

    static double? Find(List<HwReading> hw, Func<HwReading, bool> pred)
    {
        foreach (var r in hw) if (pred(r)) return r.Value;
        return null;
    }

    static void Derive(Snapshot s)
    {
        var hw = s.Hw;
        s.GMhz ??= Find(hw, r => r.Type == 6 && Has(r.Group, "GPU") && Has(r.Label, "clock") && !Has(r.Label, "memory"));
        s.GW ??= Find(hw, r => r.Type == 5 && Has(r.Group, "GPU") && Has(r.Label, "power")) ?? Find(hw, r => r.Type == 5 && Has(r.Label, "GT Cores"));
        s.CW ??= Find(hw, r => r.Type == 5 && Has(r.Label, "CPU Package Power"));
        s.CT ??= Find(hw, r => r.Type == 1 && Has(r.Label, "CPU Package"));
    }

    public void Dispose()
    {
        SetActive(false);
        _tel?.Dispose();
        _arc.Dispose();
    }
}
