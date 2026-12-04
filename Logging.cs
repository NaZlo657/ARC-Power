using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Management;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace ArcPower;

/// <summary>Журнал событий (профили, игры, ошибки) в C:\ProgramData\ArcPower\logs.</summary>
static class Log
{
    static readonly object L = new();
    public static string Dir => Path.Combine(Config.Dir, "logs");

    public static void Info(string cat, string msg) => Write("INFO", cat, msg);
    public static void Error(string cat, Exception ex) => Write("ERR ", cat, ex.ToString());

    static void Write(string lvl, string cat, string msg)
    {
        try
        {
            lock (L)
            {
                Directory.CreateDirectory(Dir);
                File.AppendAllText(Path.Combine(Dir, $"events-{DateTime.Now:yyyyMMdd}.log"),
                    $"{DateTime.Now:HH:mm:ss.fff} [{lvl}] {cat}: {msg}\n");
            }
        }
        catch { }
    }
}

/// <summary>Запись сессии: раз в секунду строка CSV (метрики + все датчики HWiNFO) и итоговая сводка.</summary>
sealed class Recorder
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static string Dir => Path.Combine(Config.Dir, "sessions");

    static readonly string[] Cols =
    {
        "time", "t_sec", "profile", "ac", "game", "battery_pct", "bat_w", "cpu_pct", "cpu_mhz", "gpu3d_pct",
        "fps", "fps_1low", "frame_ms", "fps_proc", "gpu_mhz", "gpu_w", "cpu_w", "cpu_temp", "gpu_req_mhz", "gpu_temp", "gpu_thr", "marker"
    };

    sealed class Acc { public double Sum, Min = double.MaxValue, Max = double.MinValue; public int N; }

    StreamWriter? _w;
    List<HwReading>? _hw;
    string? _marker;
    readonly Dictionary<string, Acc> _st = new();
    readonly Dictionary<string, HwReading> _hwMeta = new();
    readonly HashSet<string> _profiles = new(), _procs = new();

    public bool On { get; private set; }
    public DateTime Started { get; private set; }
    public int Rows { get; private set; }
    public string Label { get; private set; } = "";
    public string CsvPath { get; private set; } = "";
    public string KeySummary { get; private set; } = "";
    public List<(string Title, string Value, string Unit)> Cards { get; private set; } = new();
    public string LastSummary { get; private set; } = "";

    public void Start(string label)
    {
        if (On) return;
        Directory.CreateDirectory(Dir);
        Started = DateTime.Now;
        Label = label;
        Rows = 0;
        _hw = null; _marker = null;
        _st.Clear(); _hwMeta.Clear(); _profiles.Clear(); _procs.Clear();
        CsvPath = Path.Combine(Dir, $"session-{Started:yyyyMMdd-HHmmss}.csv");
        _w = new StreamWriter(CsvPath, false, new UTF8Encoding(true));
        On = true;
        Log.Info("rec", "старт записи: " + label);
    }

    public void Marker(string text)
    {
        _marker = text;
        Log.Info("mark", text);
    }

    static string Csv(string s) => s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    void Stat(string key, double? v)
    {
        if (!v.HasValue) return;
        if (!_st.TryGetValue(key, out var a)) _st[key] = a = new Acc();
        a.Sum += v.Value; a.N++;
        if (v.Value < a.Min) a.Min = v.Value;
        if (v.Value > a.Max) a.Max = v.Value;
    }

    public void Add(Snapshot s, string profile, bool ac, bool game, int batt)
    {
        if (!On || _w == null) return;
        if (_hw == null)
        {
            _hw = s.Hw.ToList();
            foreach (var r in _hw) _hwMeta.TryAdd(r.Key, r);
            var head = Cols.Concat(_hw.Select(r => "hw:" + r.Group + "|" + r.Label + " [" + r.Unit + "]")).Select(Csv);
            _w.WriteLine(string.Join(",", head));
        }

        string N(double? v) => v.HasValue ? v.Value.ToString("0.##", Inv) : "";
        var f = new List<string>
        {
            s.Time.ToString("HH:mm:ss"), ((int)(s.Time - Started).TotalSeconds).ToString(Inv),
            Csv(profile), ac ? "1" : "0", game ? "1" : "0", batt.ToString(Inv),
            N(s.BatW), N(s.Cpu), N(s.Mhz), N(s.Gpu), N(s.Fps), N(s.Low1), N(s.FrameMs), Csv(s.FpsProc ?? ""),
            N(s.GMhz), N(s.GW), N(s.CW), N(s.CT), N(s.GReq), N(s.GTemp), s.GHasThr ? s.GThrottle.ToString(Inv) : "", Csv(_marker ?? "")
        };
        _marker = null;

        Stat("bat_w", s.BatW); Stat("cpu_pct", s.Cpu); Stat("cpu_mhz", s.Mhz); Stat("gpu3d_pct", s.Gpu);
        Stat("fps", s.Fps); Stat("fps_1low", s.Low1); Stat("frame_ms", s.FrameMs);
        Stat("gpu_mhz", s.GMhz); Stat("gpu_w", s.GW); Stat("cpu_w", s.CW); Stat("cpu_temp", s.CT);
        Stat("gpu_req_mhz", s.GReq); Stat("gpu_temp", s.GTemp);
        if (s.GHasThr)
        {
            Stat("thr_cur", (s.GThrottle & 4) != 0 ? 1 : 0);
            Stat("thr_pwr", (s.GThrottle & 3) != 0 ? 1 : 0);
            Stat("thr_therm", (s.GThrottle & 8) != 0 ? 1 : 0);
        }
        _profiles.Add(profile);
        if (!string.IsNullOrEmpty(s.FpsProc)) _procs.Add(s.FpsProc!);

        var map = new Dictionary<string, double>();
        foreach (var r in s.Hw) map.TryAdd(r.Key, r.Value);
        foreach (var c in _hw)
        {
            if (map.TryGetValue(c.Key, out var val)) { f.Add(val.ToString("0.##", Inv)); Stat("hw:" + c.Key, val); }
            else f.Add("");
        }

        _w.WriteLine(string.Join(",", f));
        _w.Flush();
        Rows++;
    }

    string Build()
    {
        var sb = new StringBuilder();
        var dur = DateTime.Now - Started;
        sb.AppendLine("Сессия: " + Label);
        sb.AppendLine($"Начало: {Started:yyyy-MM-dd HH:mm:ss}, длительность: {(int)dur.TotalSeconds} с, строк: {Rows}");
        sb.AppendLine("Профили: " + string.Join(", ", _profiles));
        sb.AppendLine("Процессы с FPS: " + (_procs.Count > 0 ? string.Join(", ", _procs) : "нет данных"));
        void Line(string name, string key, string unit)
        {
            if (_st.TryGetValue(key, out var x) && x.N > 0)
                sb.AppendLine($"{name}: среднее {(x.Sum / x.N).ToString("0.##", Inv)} / мин {x.Min.ToString("0.##", Inv)} / макс {x.Max.ToString("0.##", Inv)} {unit}");
        }
        Line("FPS", "fps", ""); Line("1% low", "fps_1low", ""); Line("Кадр", "frame_ms", "мс");
        Line("CPU загрузка", "cpu_pct", "%"); Line("CPU частота", "cpu_mhz", "МГц");
        Line("GPU 3D", "gpu3d_pct", "%"); Line("GPU частота", "gpu_mhz", "МГц"); Line("GPU мощность", "gpu_w", "Вт");
        Line("CPU мощность", "cpu_w", "Вт"); Line("CPU темп.", "cpu_temp", "°C"); Line("Батарея", "bat_w", "Вт");
        Line("GPU запрошенная частота", "gpu_req_mhz", "МГц"); Line("GPU темп.", "gpu_temp", "°C");
        void Pct(string name, string key)
        {
            if (_st.TryGetValue(key, out var z) && z.N > 0)
                sb.AppendLine($"{name}: {(z.Sum / z.N * 100).ToString("0.#", Inv)} % времени");
        }
        Pct("GPU ограничен по току", "thr_cur"); Pct("GPU ограничен по мощности", "thr_pwr"); Pct("GPU ограничен по температуре", "thr_therm");
        Cards = new();
        void Card(string title, string key, string unit, string fmt)
        {
            if (_st.TryGetValue(key, out var q) && q.N > 0) Cards.Add((title, (q.Sum / q.N).ToString(fmt, Inv), unit));
        }
        Card("Средний FPS", "fps", "", "0"); Card("FPS · 1% low", "fps_1low", "", "0");
        Card("Частота ГП", "gpu_mhz", "МГц", "0"); Card("Мощность ГП", "gpu_w", "Вт", "0.0");
        Card("Загрузка ГП", "gpu3d_pct", "%", "0"); Card("Мощность ЦП", "cpu_w", "Вт", "0.0");
        if (_st.TryGetValue("thr_cur", out var tc) && tc.N > 0) Cards.Add(("ГП упирался в ток", (tc.Sum / tc.N * 100).ToString("0", Inv), "% времени"));
        KeySummary = sb.ToString();

        sb.AppendLine();
        sb.AppendLine("=== Все датчики HWiNFO (среднее / мин / макс) ===");
        foreach (var kv in _hwMeta)
            if (_st.TryGetValue("hw:" + kv.Key, out var y) && y.N > 0)
                sb.AppendLine($"{kv.Value.Group} | {kv.Value.Label} [{kv.Value.Unit}]: {(y.Sum / y.N).ToString("0.##", Inv)} / {y.Min.ToString("0.##", Inv)} / {y.Max.ToString("0.##", Inv)}");
        return sb.ToString();
    }

    public string Stop()
    {
        if (!On) return KeySummary;
        On = false;
        try { _w?.Flush(); _w?.Dispose(); } catch { }
        _w = null;
        LastSummary = Build();
        try { File.WriteAllText(Path.ChangeExtension(CsvPath, null) + ".summary.txt", LastSummary, new UTF8Encoding(true)); } catch { }
        Log.Info("rec", "стоп записи, строк: " + Rows);
        return KeySummary;
    }
}

/// <summary>Экспорт всего нужного для разбора в один ZIP.</summary>
static class LogExport
{
    static string Reg(string key, string name) => Registry.GetValue(key, name, "?")?.ToString() ?? "?";

    static void AddText(ZipArchive za, string name, string text)
    {
        var e = za.CreateEntry(name);
        using var sw = new StreamWriter(e.Open(), new UTF8Encoding(false));
        sw.Write(text);
    }

    static void AddFile(ZipArchive za, string path, string name)
    {
        try
        {
            var e = za.CreateEntry(name);
            using var src = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var dst = e.Open();
            src.CopyTo(dst);
        }
        catch (Exception ex) { Log.Error("export", ex); }
    }

    static string Capture(string exe, string args)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var psi = new ProcessStartInfo(exe, args)
            {
                RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true,
                StandardOutputEncoding = Encoding.GetEncoding(866)
            };
            using var p = Process.Start(psi)!;
            var o = p.StandardOutput.ReadToEnd();
            p.WaitForExit(15000);
            return o;
        }
        catch (Exception ex) { return "ошибка: " + ex.Message; }
    }

    static string SysInfo(TrayApp app)
    {
        const string bios = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
        var sb = new StringBuilder();
        sb.AppendLine("ARC Power " + (typeof(TrayApp).Assembly.GetName().Version?.ToString() ?? "?"));
        sb.AppendLine("Время: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("ОС: " + System.Runtime.InteropServices.RuntimeInformation.OSDescription + " (" + Environment.OSVersion.Version + ")");
        sb.AppendLine("CPU: " + Reg(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString"));
        sb.AppendLine("Модель: " + Reg(bios, "SystemManufacturer") + " " + Reg(bios, "SystemProductName"));
        sb.AppendLine("BIOS: " + Reg(bios, "BIOSVendor") + " " + Reg(bios, "BIOSVersion") + " " + Reg(bios, "BIOSReleaseDate"));
        sb.AppendLine("RAM: " + GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1048576 + " МБ");
        try
        {
            using var s = new ManagementObjectSearcher("SELECT Name, DriverVersion FROM Win32_VideoController");
            foreach (ManagementObject o in s.Get()) { sb.AppendLine($"GPU: {o["Name"]}, драйвер {o["DriverVersion"]}"); o.Dispose(); }
        }
        catch (Exception ex) { sb.AppendLine("GPU: ошибка " + ex.Message); }
        sb.AppendLine("Экран: " + Display.Describe());
        sb.AppendLine("Питание: " + (Engine.IsAc() ? "от сети" : "от батареи") + ", заряд " + (int)Math.Round(SystemInformation.PowerStatus.BatteryLifePercent * 100) + "%");
        sb.AppendLine("Windows Power Mode: " + TrayApp.OverlayName());
        try { var g = Native.ActiveScheme(); sb.AppendLine("Активная схема: " + g + " (" + Native.Name(g) + ")"); } catch { }
        sb.AppendLine("Профиль ARC Power: " + (app.E.Current?.Id ?? "нет"));
        sb.AppendLine("GPU API (Level Zero/IGCL): " + (app.Mx.Arc.Ok ? "работает, " + app.Mx.Arc.Backend : "нет данных"));
        sb.AppendLine("HWiNFO shared memory (необязательно): " + (HwInfo.Read() != null ? "найден" : "не найден"));
        sb.AppendLine("FPS-монитор (ETW): " + (app.Mx.FpsError ?? "ошибок нет"));
        return sb.ToString();
    }

    static string HwDump()
    {
        var hw = HwInfo.Read();
        if (hw == null) return "HWiNFO shared memory не найден (запусти HWiNFO и включи Shared Memory Support).";
        var sb = new StringBuilder();
        foreach (var r in hw) sb.AppendLine($"type={r.Type}\t{r.Group}\t{r.Label}\t{r.Value.ToString("0.##", CultureInfo.InvariantCulture)} {r.Unit}");
        return sb.ToString();
    }

    public static string Run(TrayApp app)
    {
        var dir = Path.Combine(Config.Dir, "exports");
        Directory.CreateDirectory(dir);
        var zip = Path.Combine(dir, $"ArcPower-logs-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
        using (var za = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            AddText(za, "system.txt", SysInfo(app));
            AddText(za, "diag.json", JsonSerializer.Serialize(Diag.Read(), new JsonSerializerOptions { WriteIndented = true }));
            AddText(za, "hwinfo-sensors.txt", HwDump());
            AddText(za, "arc-debug.txt", app.Mx.Arc.Dump() + "\n--- Windows ---\n" + Telemetry.Notes);
            string pc = "";
            try { pc = Capture("powercfg", "/qh " + Native.ActiveScheme()); } catch (Exception ex) { pc = ex.Message; }
            AddText(za, "powercfg-active.txt", pc);
            if (File.Exists(Config.FilePath)) AddFile(za, Config.FilePath, "config.json");

            if (Directory.Exists(Log.Dir))
                foreach (var f in Directory.GetFiles(Log.Dir, "events-*.log").OrderByDescending(x => x).Take(2))
                    AddFile(za, f, "logs/" + Path.GetFileName(f));

            if (Directory.Exists(Recorder.Dir))
                foreach (var csv in Directory.GetFiles(Recorder.Dir, "session-*.csv").OrderByDescending(x => x).Take(3))
                {
                    AddFile(za, csv, "sessions/" + Path.GetFileName(csv));
                    var sum = Path.ChangeExtension(csv, null) + ".summary.txt";
                    if (File.Exists(sum)) AddFile(za, sum, "sessions/" + Path.GetFileName(sum));
                }
        }
        Log.Info("export", zip);
        return zip;
    }
}
