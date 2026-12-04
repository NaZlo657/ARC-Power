using System.Diagnostics;

namespace ArcPower;

/// <summary>Во время игры: игре — High-приоритет без EcoQoS; фону (браузеры, лаунчеры, телеметрия) — режим эффективности
/// (E-ядра, низкая частота) + BelowNormal. Это отдаёт токовый/тепловой бюджет и память видеоядру. После игры всё возвращается.</summary>
sealed class Boost
{
    readonly Config _c;
    readonly Dictionary<int, (string Name, ProcessPriorityClass Prio)> _bg = new();
    readonly Dictionary<int, ProcessPriorityClass?> _fg = new();
    readonly HashSet<int> _skip = new();
    public bool Active { get; private set; }

    public Boost(Config c) => _c = c;

    public string[] Names => _bg.Values.Select(v => v.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray();

    public void Update(bool game, List<int> gamePids)
    {
        if (!game) { if (Active) Leave(); return; }
        if (!Active) Log.Info("boost", "игровой режим: вход");
        Active = true;

        if (_c.BoostGame)
        {
            foreach (var pid in gamePids)
                if (!_fg.ContainsKey(pid)) Prioritize(pid);
        }
        else RestoreGames();

        if (_c.BoostBackground)
        {
            var names = new HashSet<string>(_c.Background.Select(Path.GetFileNameWithoutExtension)!, StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (_bg.ContainsKey(p.Id) || _skip.Contains(p.Id) || gamePids.Contains(p.Id)) continue;
                    if (!names.Contains(p.ProcessName)) continue;
                    try { Throttle(p); } catch { _skip.Add(p.Id); } // защищённые процессы — не трогаем и не повторяем
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        else RestoreBackground();
    }

    void Prioritize(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            var old = p.PriorityClass;
            _fg[pid] = old;
            if (old != ProcessPriorityClass.RealTime) p.PriorityClass = ProcessPriorityClass.High;
            SysNative.SetEco(pid, 0);
        }
        catch { _fg[pid] = null; }
    }

    void Throttle(Process p)
    {
        var prio = p.PriorityClass;
        SysNative.SetEco(p.Id, 1);
        _bg[p.Id] = (p.ProcessName, prio);
        if (prio == ProcessPriorityClass.Normal || prio == ProcessPriorityClass.AboveNormal)
            p.PriorityClass = ProcessPriorityClass.BelowNormal;
    }

    void RestoreGames()
    {
        foreach (var (pid, old) in _fg)
        {
            if (old == null) continue;
            try { using var p = Process.GetProcessById(pid); p.PriorityClass = old.Value; SysNative.SetEco(pid, -1); } catch { }
        }
        _fg.Clear();
    }

    void RestoreBackground()
    {
        foreach (var (pid, v) in _bg)
        {
            try { using var p = Process.GetProcessById(pid); p.PriorityClass = v.Prio; SysNative.SetEco(pid, -1); } catch { }
        }
        _bg.Clear();
        _skip.Clear();
    }

    public void Leave()
    {
        RestoreGames();
        RestoreBackground();
        if (Active) Log.Info("boost", "игровой режим: выход, всё возвращено");
        Active = false;
    }
}
