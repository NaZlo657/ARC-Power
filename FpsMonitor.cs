using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using System.Diagnostics;

namespace ArcPower;

sealed class FpsSample
{
    public double Fps, Low1, FrameMs;
    public string Proc = "";
    public int Pid;
}

/// <summary>FPS по событиям Present провайдера Microsoft-Windows-DXGI (как у PresentMon). Без внедрения в игры, безопасно для античитов.
/// Покрывает DX9/10/11/12. Vulkan и OpenGL здесь не видны.</summary>
sealed class FpsMonitor
{
    static readonly Guid Dxgi = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

    readonly object _lock = new();
    readonly Dictionary<int, List<double>> _t = new();
    readonly Dictionary<int, string> _names = new();
    double _latest;
    TraceEventSession? _s;
    Thread? _th;
    public string? Error { get; private set; }

    public void Start()
    {
        if (_th is { IsAlive: true }) return;
        Error = null;
        _th = new Thread(() =>
        {
            try
            {
                using var s = new TraceEventSession("ArcPowerFps");
                _s = s;
                s.EnableProvider(Dxgi, TraceEventLevel.Informational, ulong.MaxValue);
                s.Source.AllEvents += On;
                s.Source.Process();
            }
            catch (Exception ex) { Error = ex.Message; Log.Error("fps", ex); }
            finally { _s = null; }
        }) { IsBackground = true, Name = "fps-etw" };
        _th.Start();
    }

    public void Stop()
    {
        try { _s?.Stop(); } catch { }
    }

    void On(TraceEvent e)
    {
        try
        {
            if (e.ProviderGuid != Dxgi) return;
            int id = (int)e.ID;
            if (id != 42 && id != 55) return; // Present::Start, PresentMultiplaneOverlay::Start
            int pid = e.ProcessID;
            if (pid <= 4 || pid == Environment.ProcessId) return;
            double ts = e.TimeStampRelativeMSec;
            lock (_lock)
            {
                if (!_t.TryGetValue(pid, out var l)) _t[pid] = l = new List<double>();
                l.Add(ts);
                if (ts > _latest) _latest = ts;
            }
        }
        catch { }
    }

    string Name(int pid)
    {
        if (_names.TryGetValue(pid, out var n)) return n;
        try { using var p = Process.GetProcessById(pid); n = p.ProcessName; } catch { n = "pid" + pid; }
        _names[pid] = n;
        return n;
    }

    /// <summary>Берёт процесс из переднего плана, иначе самый «частый». dwm исключается.</summary>
    public FpsSample? Sample(int foregroundPid)
    {
        lock (_lock)
        {
            double now = _latest;
            if (now <= 0) return null;
            int best = 0;
            double bestRate = 0;
            foreach (var kv in _t.ToList())
            {
                var l = kv.Value;
                while (l.Count > 0 && l[0] < now - 12000) l.RemoveAt(0);
                if (l.Count == 0) { _t.Remove(kv.Key); continue; }
                double last = l[l.Count - 1];
                if (last < now - 1500) continue;
                int c = 0;
                for (int i = l.Count - 1; i >= 0 && l[i] > last - 1000; i--) c++;
                if (c < 5) continue;
                if (Name(kv.Key).Equals("dwm", StringComparison.OrdinalIgnoreCase)) continue;
                if (kv.Key == foregroundPid) { best = kv.Key; bestRate = double.MaxValue; }
                else if (c > bestRate) { best = kv.Key; bestRate = c; }
            }
            if (best == 0) return null;

            var ts = _t[best];
            double lastTs = ts[ts.Count - 1], first = lastTs;
            int n = 0;
            for (int i = ts.Count - 1; i >= 0 && ts[i] > lastTs - 1000; i--) { n++; first = ts[i]; }
            double fps = n > 1 ? (n - 1) * 1000.0 / Math.Max(1.0, lastTs - first) : 0;

            var d = new List<double>();
            for (int i = 1; i < ts.Count; i++) d.Add(ts[i] - ts[i - 1]);
            d.Sort();
            double p99 = d.Count > 0 ? d[Math.Min(d.Count - 1, (int)(d.Count * 0.99))] : 0;

            return new FpsSample
            {
                Fps = fps,
                Low1 = p99 > 0 ? 1000.0 / p99 : 0,
                FrameMs = fps > 0 ? 1000.0 / fps : 0,
                Proc = Name(best),
                Pid = best
            };
        }
    }
}
