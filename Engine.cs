using System.Diagnostics;

namespace ArcPower;

sealed class Engine
{
    public const string Prefix = "ARC Power: ";
    const string LegacyPrefix = "TecnoPower: ";
    public static bool IsOurs(string? n) => n != null && (n.StartsWith(Prefix) || n.StartsWith(LegacyPrefix));
    static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    static readonly Guid OvEfficiency = new("961cc777-2547-4f9d-8174-7d86181b8a7a");
    public static string BackupDir => Path.Combine(Config.Dir, "backup");

    public Config Cfg { get; }
    public Profile? Current { get; private set; }
    readonly Dictionary<string, Guid> _g = new();

    public Engine(Config cfg) => Cfg = cfg;

    public static bool IsAc() => SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Offline;

    /// <summary>Выбор профиля: привязанный к запущенной программе, иначе игровой, иначе по источнику питания.</summary>
    public Profile? Decide(bool ac, Detect d)
    {
        string id;
        if (d.App != null) id = ac ? d.App.ProfileAc : d.App.ProfileDc;
        else if (d.Game) id = ac ? "AC-1" : "DC-2";
        else id = ac ? Cfg.AcDefault : Cfg.DcDefault;
        return Cfg.Profiles.FirstOrDefault(p => p.Id == id)
            ?? Cfg.Profiles.FirstOrDefault(p => p.Id == (ac ? "AC-1" : "DC-2"));
    }

    public sealed class Detect
    {
        public bool Game;
        public List<int> Pids = new();
        public AppEntry? App;
    }

    static readonly HashSet<string> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        "GTA5", "GTA5_Enhanced", "PlayGTAV", "RDR2", "cyberpunk2077", "eldenring", "FortniteClient-Win64-Shipping"
    };

    Guid EnsureScheme(Profile p)
    {
        var all = Native.Schemes();
        if (_g.TryGetValue(p.Id, out var cached) && all.Contains(cached)) return cached;
        var name = Prefix + p.Name;
        var legacy = LegacyPrefix + p.Name;
        foreach (var g in all)
        {
            var nm = Native.Name(g);
            if (nm == name) { _g[p.Id] = g; return g; }
            if (nm == legacy) { Native.SetName(g, name); _g[p.Id] = g; return g; } // схема от старой версии
        }
        Guid src = all.Contains(Balanced) ? Balanced : Native.ActiveScheme();
        var n = Native.Duplicate(src);
        Native.SetName(n, name);
        _g[p.Id] = n;
        return n;
    }

    public bool IsActive(Profile p) => _g.TryGetValue(p.Id, out var g) && Native.ActiveScheme() == g;

    /// <summary>Применяет профиль. Возвращает "OK" или список настроек, которые Windows не приняла.</summary>
    public string Apply(Profile p)
    {
        var errs = new List<string>();
        var g = EnsureScheme(p);
        foreach (var (key, val) in p.V)
        {
            if (!Defs.Map.TryGetValue(key, out var d)) continue;
            uint e = Native.Write(g, d.Sub, d.Id, val);
            if (e != 0) errs.Add($"{key}={val} (код {e})");
        }
        Native.SetActive(g);
        Native.SetOverlay(p.EfficiencyOverlay ? OvEfficiency : Guid.Empty);
        Current = p;
        return errs.Count == 0 ? "OK" : "Не применилось: " + string.Join(", ", errs);
    }

    /// <summary>Ищет запущенные игры и программы из списка пользователя (и несколько известных игр).</summary>
    public Detect DetectGame()
    {
        var r = new Detect();
        if (!Cfg.GameDetect) return r;
        var byExe = new Dictionary<string, AppEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var ap in Cfg.Apps)
            if (ap.Exe != "") byExe[ap.Exe] = ap;
        foreach (var pr in Process.GetProcesses())
        {
            try
            {
                var pn = pr.ProcessName;
                if (byExe.TryGetValue(pn, out var found))
                {
                    if (r.App == null || (found.IsGame && !r.App.IsGame)) r.App = found;
                    if (found.IsGame) r.Pids.Add(pr.Id);
                }
                else if (Known.Contains(pn))
                {
                    r.Pids.Add(pr.Id);
                    r.Game = true;
                }
            }
            catch { }
            finally { pr.Dispose(); }
        }
        if (r.App != null && r.App.IsGame) r.Game = true;
        if (!r.Game && Native.D3DFullscreen()) r.Game = true;
        return r;
    }

    /// <summary>Удаляет временную схему питания (калибровка, удалённый профиль).</summary>
    public void Discard(string id)
    {
        if (!_g.TryGetValue(id, out var g)) return;
        _g.Remove(id);
        try { Native.Delete(g); } catch { }
    }

    /// <summary>Первый запуск: экспорт всех исходных схем в .pow и запоминание активной.</summary>
    public void BackupOnce()
    {
        if (Cfg.BackupDone) return;
        Directory.CreateDirectory(BackupDir);
        Cfg.OriginalScheme = Native.ActiveScheme().ToString();
        foreach (var g in Native.Schemes())
        {
            if (IsOurs(Native.Name(g))) continue;
            Run("powercfg", $"/export \"{Path.Combine(BackupDir, g + ".pow")}\" {g}");
        }
        Cfg.BackupDone = true;
        Cfg.Save();
    }

    /// <summary>Возврат исходной схемы, удаление наших схем.</summary>
    public void FactoryReset()
    {
        var orig = Guid.TryParse(Cfg.OriginalScheme, out var o) && Native.Schemes().Contains(o) ? o : Balanced;
        Native.SetActive(orig);
        Native.SetOverlay(Guid.Empty);
        foreach (var g in Native.Schemes())
            if (IsOurs(Native.Name(g))) Native.Delete(g);
        _g.Clear();
        Current = null;
    }

    /// <summary>Жёсткий сброс: powercfg -restoredefaultschemes (удаляет и пользовательские схемы; копии лежат в backup).</summary>
    public void HardReset()
    {
        Run("powercfg", "-restoredefaultschemes");
        Native.SetOverlay(Guid.Empty);
        _g.Clear();
        Current = null;
    }

    static void Run(string exe, string args)
    {
        using var pr = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false });
        pr?.WaitForExit(15000);
    }
}
