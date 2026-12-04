using System.Diagnostics;

namespace ArcPower;

sealed class CalibStep
{
    public string Phase { get; set; } = "";
    public string Label { get; set; } = "";
    public double Cap { get; set; }        // потолок частоты, МГц (0 = без лимита)
    public int Boost { get; set; }
    public double GpuScore { get; set; }
    public double CpuScore { get; set; }
    public double CpuW { get; set; }
    public double GpuMhz { get; set; }
    public double GpuW { get; set; }
    public double ThrCur { get; set; }     // доля времени, когда ГП упирался в ток, %
    public double Score { get; set; }
}

sealed class CalibResult
{
    public DateTime Date { get; set; }
    public bool HasPower { get; set; }
    public bool HasGpu { get; set; }
    public bool Applied { get; set; }
    public List<CalibStep> Steps { get; set; } = new();
    public Dictionary<string, Dictionary<string, uint>> Proposed { get; set; } = new();
    public Dictionary<string, Dictionary<string, uint>> Previous { get; set; } = new();
    public List<string> Notes { get; set; } = new();
}

/// <summary>Нагрузка на процессор для теста: N потоков считают фиксированную работу, результат это число операций в секунду.</summary>
sealed class CpuLoad
{
    readonly Thread[] _threads;
    long _ops;
    volatile bool _stop;
    DateTime _started;

    public CpuLoad(int n)
    {
        _threads = new Thread[n];
        for (int i = 0; i < n; i++)
            _threads[i] = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
    }

    public void Start()
    {
        _started = DateTime.UtcNow;
        foreach (var th in _threads) th.Start();
    }

    void Work()
    {
        double acc = 1.0001;
        uint rnd = 2463534242;
        while (!_stop)
        {
            for (int i = 0; i < 20000; i++)
            {
                rnd ^= rnd << 13; rnd ^= rnd >> 17; rnd ^= rnd << 5;
                acc = acc * 1.0000001 + Math.Sqrt(rnd & 0xFFFF) * 1e-9;
            }
            Interlocked.Add(ref _ops, 20000);
        }
        GC.KeepAlive(acc);
    }

    /// <summary>Останавливает нагрузку, возвращает миллионы операций в секунду.</summary>
    public double Stop()
    {
        _stop = true;
        foreach (var th in _threads) th.Join(2000);
        double sec = Math.Max(0.5, (DateTime.UtcNow - _started).TotalSeconds);
        return Interlocked.Read(ref _ops) / sec / 1e6;
    }
}

/// <summary>Калибровка под конкретный ноутбук: серия коротких тестов с разными настройками, из результатов выбираются значения профилей.
/// Нужны питание от сети и закрытые игры. 3D-нагрузку даёт тестовая сцена в окне программы, процессорную нагрузку создаёт сама программа.</summary>
sealed class Calibrator
{
    sealed class PlanStep
    {
        public string Phase = "", Label = "";
        public double Cap;
        public int Boost = 3, Threads, Seconds = 8;
        public bool Gpu;
    }

    readonly TrayApp _app;
    CancellationTokenSource? _cts;
    TaskCompletionSource<double>? _gpuTcs;
    string? _abort;

    public bool Running { get; private set; }
    public string State { get; private set; } = "idle";   // idle | running | done | error | cancelled
    public string Message { get; private set; } = "";
    public CalibResult? Result { get; private set; }

    public Calibrator(TrayApp app)
    {
        _app = app;
        Result = app.E.Cfg.Calib;
        if (Result != null) State = "done";
    }

    public string? Start()
    {
        if (Running) return "Калибровка уже идёт.";
        if (SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Online)
            return "Подключите ноутбук к питанию: без него калибровка не запускается.";
        if (_app.Game) return "Закройте игру перед калибровкой.";
        Running = true;
        State = "running";
        Message = "Подготовка";
        _abort = null;
        _cts = new CancellationTokenSource();
        _app.Calibrating = true;
        var ct = _cts.Token;
        _ = Task.Run(() => RunAsync(ct));
        return null;
    }

    public void Cancel() => _cts?.Cancel();

    public void GpuResult(double score, double ms) => _gpuTcs?.TrySetResult(score);

    static double R100(double x) => Math.Round(x / 100.0) * 100.0;

    static List<PlanStep> BuildPlan(double b)
    {
        var plan = new List<PlanStep>();
        int all = Environment.ProcessorCount;
        int gameThreads = Math.Max(4, all / 4);
        foreach (var f in new[] { 0.0, 1.2, 1.0, 0.8, 0.6 })
            plan.Add(new PlanStep
            {
                Phase = "eff", Cap = f == 0 ? 0 : R100(b * f), Threads = all,
                Label = f == 0 ? "Процессор без ограничения частоты" : $"Процессор с потолком {R100(b * f):0} МГц"
            });
        foreach (var f in new[] { 0.0, 1.5, 1.3, 1.15, 1.0, 0.85 })
            plan.Add(new PlanStep
            {
                Phase = "game", Cap = f == 0 ? 0 : R100(b * f), Threads = gameThreads, Gpu = true,
                Label = f == 0 ? "Игровая нагрузка без ограничения CPU" : $"Игровая нагрузка, потолок CPU {R100(b * f):0} МГц"
            });
        foreach (var m in new[] { 4, 2, 3 })
            plan.Add(new PlanStep
            {
                Phase = "boost", Cap = 0, Boost = m, Threads = all,
                Label = m == 4 ? "Turbo: Efficient Aggressive" : m == 2 ? "Turbo: Aggressive" : "Turbo: Efficient Enabled"
            });
        return plan;
    }

    Profile MakeProfile(PlanStep d)
    {
        var cfg = _app.E.Cfg;
        var src = cfg.Profiles.FirstOrDefault(p => p.Id == (d.Phase == "game" ? "AC-1" : "AC-2")) ?? cfg.Profiles.First();
        var vals = new Dictionary<string, uint>(src.V) { ["BOOST"] = (uint)d.Boost };
        if (d.Phase != "boost")
        {
            vals["FMAX1"] = (uint)d.Cap;
            if (Hardware.Current.Hybrid) vals["FMAX0"] = d.Cap == 0 ? 0u : (uint)R100(d.Cap * 0.8);
        }
        return new Profile { Id = "CAL", Name = "Калибровка", Ac = true, V = vals };
    }

    void CheckPower()
    {
        if (SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Online)
        {
            _abort = "Питание отключено, калибровка остановлена.";
            throw new OperationCanceledException();
        }
    }

    void Report(int index, int total, PlanStep d, double frac, Snapshot? snap)
    {
        double pct = (index + frac) / total * 100.0;
        _app.RaiseCalib(new
        {
            type = "calib", state = "running", index, total, phase = d.Phase, label = d.Label, pct = Math.Round(pct, 1),
            live = snap == null ? null : new
            {
                gmhz = snap.GMhz, gw = snap.GW, cw = snap.CW, cpu = snap.Cpu, mhz = snap.Mhz,
                gthr = snap.GHasThr ? ArcTelemetry.ThrottleNames(snap.GThrottle) : null
            }
        });
    }

    async Task<CalibStep> RunStep(PlanStep d, int index, int total, CancellationToken ct)
    {
        var st = new CalibStep { Phase = d.Phase, Label = d.Label, Cap = d.Cap, Boost = d.Boost };
        _app.OnUi(() => _app.E.Apply(MakeProfile(d)));
        Report(index, total, d, 0, null);
        await Task.Delay(1200, ct);

        var cpu = new CpuLoad(d.Threads);
        cpu.Start();
        if (d.Gpu)
        {
            _gpuTcs = new TaskCompletionSource<double>();
            _app.RaiseCalib(new { type = "calibGpu", cmd = "start", step = index });
        }
        var samples = new List<Snapshot>();
        try
        {
            for (int sec = 0; sec < d.Seconds; sec++)
            {
                await Task.Delay(1000, ct);
                CheckPower();
                var snap = _app.Mx.Last;
                if (snap != null && sec >= 2) samples.Add(snap);
                Report(index, total, d, (sec + 1.0) / d.Seconds, snap);
            }
        }
        finally { st.CpuScore = Math.Round(cpu.Stop(), 1); }

        if (d.Gpu)
        {
            _app.RaiseCalib(new { type = "calibGpu", cmd = "stop", step = index });
            var tcs = _gpuTcs!;
            var finished = await Task.WhenAny(tcs.Task, Task.Delay(6000, ct));
            if (finished == tcs.Task) st.GpuScore = Math.Round(tcs.Task.Result, 2);
        }

        double Avg(Func<Snapshot, double?> pick)
        {
            var v = samples.Select(pick).Where(q => q.HasValue).Select(q => q!.Value).ToList();
            return v.Count == 0 ? 0 : Math.Round(v.Average(), 2);
        }
        st.GpuMhz = Avg(q => q.GMhz);
        st.GpuW = Avg(q => q.GW);
        st.CpuW = Avg(q => q.CW);
        var withThr = samples.Where(q => q.GHasThr).ToList();
        st.ThrCur = withThr.Count == 0 ? 0 : Math.Round(withThr.Count(q => (q.GThrottle & 4) != 0) * 100.0 / withThr.Count, 0);

        await Task.Delay(1500, ct);   // пауза между шагами, чтобы не копился нагрев
        return st;
    }

    async Task RunAsync(CancellationToken ct)
    {
        var res = new CalibResult { Date = DateTime.Now };
        Profile? before = null;
        try
        {
            var hw = Hardware.Current;
            var plan = BuildPlan(hw.BaseMhz);
            _app.OnUi(() => before = _app.E.Current);
            for (int i = 0; i < plan.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                res.Steps.Add(await RunStep(plan[i], i, plan.Count, ct));
            }
            Analyze(res, hw);
            Result = res;
            State = "done";
            Message = "Готово";
            _app.OnUi(() => { _app.E.Cfg.Calib = res; _app.E.Cfg.Save(); });
        }
        catch (OperationCanceledException)
        {
            State = "cancelled";
            Message = _abort ?? "Калибровка отменена.";
        }
        catch (Exception ex)
        {
            State = "error";
            Message = ex.Message;
            Log.Error("calib", ex);
        }
        finally
        {
            _app.OnUi(() =>
            {
                _app.Calibrating = false;
                if (before != null) _app.Reapply(before); else _app.Reevaluate();
                _app.E.Discard("CAL");
            });
            Running = false;
            _app.RaiseCalib(new { type = "calib", state = State, message = Message, result = State == "done" ? Result : null });
        }
    }

    void Analyze(CalibResult res, HwSpec hw)
    {
        double b = hw.BaseMhz;
        var cfg = _app.E.Cfg;
        res.HasPower = res.Steps.Any(x => x.CpuW > 0.5);
        res.HasGpu = res.Steps.Any(x => x.GpuScore > 0);
        uint R(double v) => (uint)R100(v);

        var game = res.Steps.Where(x => x.Phase == "game" && x.GpuScore > 0).ToList();
        if (game.Count > 0)
        {
            double maxG = game.Max(x => x.GpuScore), maxC = Math.Max(1, game.Max(x => x.CpuScore));
            foreach (var g in game)
                g.Score = Math.Round(Math.Sqrt(Math.Max(0.01, g.GpuScore / maxG) * Math.Max(0.01, g.CpuScore / maxC)) * 100, 1);
            double top = game.Max(x => x.Score);
            var best = game.Where(x => x.Score >= top * 0.99).OrderByDescending(x => x.GpuScore).First();
            var pv = new Dictionary<string, uint> { ["FMAX1"] = best.Cap == 0 ? 0u : R(best.Cap) };
            if (hw.Hybrid) pv["FMAX0"] = best.Cap == 0 ? 0u : R(best.Cap * 0.8);
            res.Proposed["AC-1"] = pv;
        }
        else res.Notes.Add("Игровая нагрузка не измерена: тестовая 3D-сцена недоступна. Профиль для игр оставлен без изменений.");

        var boost = res.Steps.Where(x => x.Phase == "boost" && x.CpuScore > 0).ToList();
        if (boost.Count > 0)
        {
            double topB = boost.Max(x => x.CpuScore);
            var bb = boost.Where(x => x.CpuScore >= topB * 0.985).OrderByDescending(x => x.Boost == 4 ? 2 : x.Boost == 3 ? 1 : 0).First();
            res.Proposed["AC-2"] = new Dictionary<string, uint> { ["BOOST"] = (uint)bb.Boost };
        }

        var eff = res.Steps.Where(x => x.Phase == "eff" && x.Cap > 0).ToList();
        if (eff.Count > 0 && res.HasPower)
        {
            foreach (var e in eff) e.Score = e.CpuW > 0.5 ? Math.Round(e.CpuScore / e.CpuW, 2) : 0;
            double topE = eff.Max(x => x.Score);
            var low = eff.Where(x => x.Cap <= b + 1).OrderByDescending(x => x.Score).FirstOrDefault();
            var mid = eff.Where(x => x.Score >= topE * 0.85 && x.Cap <= b * 1.25).OrderByDescending(x => x.Cap).FirstOrDefault();
            if (low != null) res.Proposed["DC-1"] = new Dictionary<string, uint> { ["FMAX1"] = R(low.Cap) };
            if (mid != null) res.Proposed["DC-2"] = new Dictionary<string, uint> { ["FMAX1"] = R(Math.Max(mid.Cap, low?.Cap ?? 0)) };
        }
        else res.Notes.Add("Windows не отдаёт мощность процессора на этом ноутбуке: профили для работы от батареи оставлены без изменений.");

        foreach (var kv in res.Proposed)
        {
            var prof = cfg.Profiles.FirstOrDefault(x => x.Id == kv.Key);
            if (prof == null) continue;
            var prev = new Dictionary<string, uint>();
            foreach (var key in kv.Value.Keys) prev[key] = prof.V.TryGetValue(key, out var old) ? old : 0u;
            res.Previous[kv.Key] = prev;
        }
    }

    public void Apply()
    {
        var res = Result;
        if (res == null) return;
        var cfg = _app.E.Cfg;
        foreach (var kv in res.Proposed)
        {
            var prof = cfg.Profiles.FirstOrDefault(x => x.Id == kv.Key);
            if (prof == null) continue;
            foreach (var val in kv.Value) prof.V[val.Key] = val.Value;
        }
        res.Applied = true;
        cfg.Calib = res;
        cfg.Save();
        _app.Reevaluate();
    }

    public void Revert()
    {
        var res = Result;
        if (res == null) return;
        var cfg = _app.E.Cfg;
        foreach (var kv in res.Previous)
        {
            var prof = cfg.Profiles.FirstOrDefault(x => x.Id == kv.Key);
            if (prof == null) continue;
            foreach (var val in kv.Value) prof.V[val.Key] = val.Value;
        }
        res.Applied = false;
        cfg.Calib = res;
        cfg.Save();
        _app.Reevaluate();
    }
}
