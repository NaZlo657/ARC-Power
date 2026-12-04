using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace ArcPower;

/// <summary>P/Invoke к Level Zero (ze_loader.dll) и Intel IGCL (ControlLib.dll). Обе библиотеки ставит графический драйвер Intel.</summary>
static class ArcNative
{
    static ArcNative()
    {
        try { NativeLibrary.SetDllImportResolver(typeof(ArcNative).Assembly, Resolve); } catch { }
    }

    static IntPtr Resolve(string name, Assembly asm, DllImportSearchPath? sp)
    {
        if (name != "ze_loader" && name != "ControlLib") return IntPtr.Zero;
        string file = name + ".dll";
        if (NativeLibrary.TryLoad(file, out var h)) return h;
        try
        {
            var store = @"C:\Windows\System32\DriverStore\FileRepository";
            foreach (var dir in Directory.GetDirectories(store, "*igd*"))
            {
                var full = Path.Combine(dir, file);
                if (File.Exists(full) && NativeLibrary.TryLoad(full, out h)) return h;
            }
        }
        catch { }
        return IntPtr.Zero;
    }

    // ----- Level Zero core -----
    [DllImport("ze_loader")] public static extern int zeInit(uint flags);
    [DllImport("ze_loader")] public static extern int zeDriverGet(ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zeDeviceGet(IntPtr drv, ref uint n, IntPtr[]? p);
    // ----- Level Zero Sysman -----
    [DllImport("ze_loader")] public static extern int zesInit(uint flags);
    [DllImport("ze_loader")] public static extern int zesDriverGet(ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zesDeviceGet(IntPtr drv, ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zesDeviceEnumFrequencyDomains(IntPtr dev, ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zesFrequencyGetProperties(IntPtr h, IntPtr props);
    [DllImport("ze_loader")] public static extern int zesFrequencyGetState(IntPtr h, IntPtr state);
    [DllImport("ze_loader")] public static extern int zesDeviceEnumPowerDomains(IntPtr dev, ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zesPowerGetEnergyCounter(IntPtr h, IntPtr counter);
    [DllImport("ze_loader")] public static extern int zesDeviceEnumTemperatureSensors(IntPtr dev, ref uint n, IntPtr[]? p);
    [DllImport("ze_loader")] public static extern int zesTemperatureGetState(IntPtr h, out double temp);
    // ----- Intel IGCL -----
    [DllImport("ControlLib")] public static extern int ctlInit(IntPtr args, out IntPtr api);
    [DllImport("ControlLib")] public static extern int ctlEnumerateDevices(IntPtr api, ref uint n, IntPtr[]? devs);
    [DllImport("ControlLib")] public static extern int ctlPowerTelemetryGet(IntPtr dev, IntPtr tel);
}

sealed class ArcSample
{
    public double? Mhz, ReqMhz, Watts, Temp;
    public uint Throttle;
    public bool HasThrottle;
}

/// <summary>Частота, мощность, температура и причины ограничения Intel Arc напрямую из драйвера, без сторонних программ.
/// Структуры написаны по заголовкам Level Zero/IGCL; всё, что удалось или не удалось, пишется в arc-debug.txt.
/// Защитный файл arc.guard отключает опрос, если прошлый запуск упал во время работы с драйвером.</summary>
sealed class ArcTelemetry : IDisposable
{
    public static bool Enabled = true;
    static string GuardPath => Path.Combine(Config.Dir, "arc.guard");
    public static void ClearGuard() { try { File.Delete(GuardPath); } catch { } }

    delegate int DriverGet(ref uint n, IntPtr[]? p);
    delegate int DeviceGet(IntPtr drv, ref uint n, IntPtr[]? p);

    readonly StringBuilder _dbg = new();
    bool _inited, _dead, _logged;
    int _good, _errs, _powLogs;
    IntPtr _freq, _temp, _igDev, _stateBuf, _cntBuf, _igBuf;
    IntPtr[] _pwr = Array.Empty<IntPtr>();
    int _stateStype, _igSize, _igVer;
    readonly Dictionary<int, (ulong E, ulong T)> _prev = new();
    double _igPrevE = -1, _igPrevT;

    public bool Ok { get; private set; }
    public string Backend { get; private set; } = "—";

    public static string[] ThrottleNames(uint f)
    {
        var l = new List<string>();
        if ((f & 1) != 0) l.Add("средняя мощность");
        if ((f & 2) != 0) l.Add("пиковая мощность");
        if ((f & 4) != 0) l.Add("ток");
        if ((f & 8) != 0) l.Add("температура");
        if ((f & 16) != 0) l.Add("блок питания");
        return l.ToArray();
    }

    void D(string s) { lock (_dbg) { if (_dbg.Length < 30000) _dbg.AppendLine($"{DateTime.Now:HH:mm:ss.fff} {s}"); } }
    public string Dump() { lock (_dbg) return _dbg.Length == 0 ? "(опрос GPU ещё не запускался)" : _dbg.ToString(); }
    static string R(int r) => "0x" + ((uint)r).ToString("X");

    static IntPtr Buf(int n)
    {
        var p = Marshal.AllocHGlobal(n);
        Zero(p, n);
        return p;
    }
    static void Zero(IntPtr p, int n) { for (int i = 0; i + 8 <= n; i += 8) Marshal.WriteInt64(p, i, 0); }
    static double Dbl(IntPtr p, int off) => BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p, off));
    static string Hex(IntPtr p, int n) { var b = new byte[n]; Marshal.Copy(p, b, 0, n); return BitConverter.ToString(b); }
    static bool Freq(double v) => !double.IsNaN(v) && v >= 0 && v < 8000;

    static IEnumerable<int> Stypes(int expected)
    {
        yield return expected;
        for (int i = 1; i <= 0x40; i++) if (i != expected) yield return i;
    }

    public void Init()
    {
        if (_inited) return;
        _inited = true;
        if (!Enabled) { D("отключено в настройках"); return; }
        if (File.Exists(GuardPath)) { D("отключено: прошлый запуск завершился сбоем при работе с драйвером. Включи «Повторить» во вкладке Система."); return; }
        try { Directory.CreateDirectory(Config.Dir); File.WriteAllText(GuardPath, DateTime.Now.ToString("o")); } catch { }

        _stateBuf = Buf(256); _cntBuf = Buf(32); _igBuf = Buf(2048);
        try { Level0(); } catch (Exception ex) { D("Level Zero: исключение " + ex.GetType().Name + ": " + ex.Message); }
        try { Igcl(); } catch (Exception ex) { D("IGCL: исключение " + ex.GetType().Name + ": " + ex.Message); }

        Ok = _freq != IntPtr.Zero || _igDev != IntPtr.Zero;
        Backend = _freq != IntPtr.Zero ? (_igDev != IntPtr.Zero ? "Level Zero + IGCL" : "Level Zero") : (_igDev != IntPtr.Zero ? "IGCL" : "—");
        D($"итог: ok={Ok}, backend={Backend}, мощность через L0: {_pwr.Length} доменов");
        if (!Ok) ClearGuard();
    }

    // ------------------------------------------------------------ Level Zero
    IntPtr[] Pick(DriverGet dg, DeviceGet dv, string tag)
    {
        var res = new List<IntPtr>();
        uint nd = 0;
        int r = dg(ref nd, null);
        D($"{tag}DriverGet → {R(r)}, n={nd}");
        if (r != 0 || nd == 0) return res.ToArray();
        var drv = new IntPtr[nd];
        if (dg(ref nd, drv) != 0) return res.ToArray();
        foreach (var d in drv)
        {
            uint n = 0;
            r = dv(d, ref n, null);
            D($"{tag}DeviceGet → {R(r)}, n={n}");
            if (r != 0 || n == 0) continue;
            var devs = new IntPtr[n];
            if (dv(d, ref n, devs) == 0) res.AddRange(devs);
        }
        return res.ToArray();
    }

    void Level0()
    {
        Environment.SetEnvironmentVariable("ZES_ENABLE_SYSMAN", "1");
        try { D("zeInit → " + R(ArcNative.zeInit(0))); }
        catch (Exception ex) { D("ze_loader.dll недоступен: " + ex.GetType().Name + " " + ex.Message); return; }
        try { D("zesInit → " + R(ArcNative.zesInit(0))); }
        catch (EntryPointNotFoundException) { D("zesInit отсутствует в loader"); }

        var devices = new List<IntPtr>();
        try { devices.AddRange(Pick(ArcNative.zesDriverGet, ArcNative.zesDeviceGet, "zes")); } catch (EntryPointNotFoundException) { D("zesDriverGet отсутствует"); }
        if (devices.Count == 0)
        {
            try { devices.AddRange(Pick(ArcNative.zeDriverGet, ArcNative.zeDeviceGet, "ze")); } catch (EntryPointNotFoundException) { }
        }
        D($"устройств Level Zero: {devices.Count}");
        foreach (var dev in devices)
            if (Attach(dev)) break;
    }

    bool Attach(IntPtr dev)
    {
        uint nf = 0;
        int r = ArcNative.zesDeviceEnumFrequencyDomains(dev, ref nf, null);
        D($"  EnumFrequencyDomains → {R(r)}, n={nf}");
        if (r != 0 || nf == 0) return false;
        var hs = new IntPtr[nf];
        if (ArcNative.zesDeviceEnumFrequencyDomains(dev, ref nf, hs) != 0) return false;

        IntPtr pick = IntPtr.Zero;
        var props = Buf(256);
        foreach (var h in hs)
        {
            foreach (var st in Stypes(0x9))
            {
                Zero(props, 256);
                Marshal.WriteInt32(props, 0, st);
                if (ArcNative.zesFrequencyGetProperties(h, props) != 0) continue;
                int type = Marshal.ReadInt32(props, 16);
                D($"  freq props (stype=0x{st:X}): type={type}, min={Dbl(props, 32):0}, max={Dbl(props, 40):0}, raw={Hex(props, 48)}");
                if (type == 0 && pick == IntPtr.Zero) pick = h; // ZES_FREQ_DOMAIN_GPU
                break;
            }
        }
        if (pick == IntPtr.Zero) pick = hs[0];

        foreach (var st in Stypes(0x1B))
        {
            Zero(_stateBuf, 256);
            Marshal.WriteInt32(_stateBuf, 0, st);
            if (ArcNative.zesFrequencyGetState(pick, _stateBuf) != 0) continue;
            _stateStype = st;
            D($"  freq state (stype=0x{st:X}): raw={Hex(_stateBuf, 64)}");
            break;
        }
        if (_stateStype == 0) { D("  zesFrequencyGetState не сработал ни с одним stype"); return false; }
        _freq = pick;

        uint np = 0;
        r = ArcNative.zesDeviceEnumPowerDomains(dev, ref np, null);
        D($"  EnumPowerDomains → {R(r)}, n={np}");
        if (r == 0 && np > 0)
        {
            var p = new IntPtr[np];
            if (ArcNative.zesDeviceEnumPowerDomains(dev, ref np, p) == 0) _pwr = p;
        }

        uint nt = 0;
        r = ArcNative.zesDeviceEnumTemperatureSensors(dev, ref nt, null);
        D($"  EnumTemperatureSensors → {R(r)}, n={nt}");
        if (r == 0 && nt > 0)
        {
            var t = new IntPtr[nt];
            if (ArcNative.zesDeviceEnumTemperatureSensors(dev, ref nt, t) == 0) _temp = t[0];
        }
        return true;
    }

    // ------------------------------------------------------------ IGCL
    void Igcl()
    {
        if (_freq != IntPtr.Zero && _pwr.Length > 0) return; // Level Zero уже даёт всё нужное

        var args = Buf(64);
        IntPtr api = IntPtr.Zero;
        int r = -1;
        for (int minor = 0; minor <= 3 && api == IntPtr.Zero; minor++)
        {
            Zero(args, 64);
            Marshal.WriteInt32(args, 0, 36);                 // Size
            Marshal.WriteByte(args, 4, 0);                   // Version
            Marshal.WriteInt32(args, 8, (1 << 16) | minor);  // AppVersion
            r = ArcNative.ctlInit(args, out api);
            D($"ctlInit(1.{minor}) → {R(r)}");
            if (r != 0) api = IntPtr.Zero;
        }
        if (api == IntPtr.Zero) return;

        uint n = 0;
        r = ArcNative.ctlEnumerateDevices(api, ref n, null);
        D($"ctlEnumerateDevices → {R(r)}, n={n}");
        if (r != 0 || n == 0) return;
        var devs = new IntPtr[n];
        if (ArcNative.ctlEnumerateDevices(api, ref n, devs) != 0) return;

        foreach (var d in devs)
        {
            for (int ver = 0; ver <= 1; ver++)
                for (int size = 8; size <= 1024; size += 8)
                {
                    Zero(_igBuf, 2048);
                    Marshal.WriteInt32(_igBuf, 0, size);
                    Marshal.WriteByte(_igBuf, 4, (byte)ver);
                    if (ArcNative.ctlPowerTelemetryGet(d, _igBuf) != 0) continue;
                    _igDev = d; _igSize = size; _igVer = ver;
                    D($"ctlPowerTelemetryGet: Size={size}, Version={ver}, raw={Hex(_igBuf, 256)}");
                    return;
                }
        }
        D("ctlPowerTelemetryGet не сработал ни с одним Size/Version");
    }

    static double Item(IntPtr p, int off, int type)
    {
        long raw = Marshal.ReadInt64(p, off);
        return type switch
        {
            9 => BitConverter.Int64BitsToDouble(raw),
            8 => BitConverter.Int32BitsToSingle((int)raw),
            7 => (double)(ulong)raw,
            6 => raw,
            5 => (uint)raw,
            4 => (int)raw,
            _ => 0
        };
    }

    // ------------------------------------------------------------ опрос
    void Err(string what, Exception ex)
    {
        if (++_errs <= 5) D($"ошибка {what}: {ex.GetType().Name} {ex.Message}");
    }

    public ArcSample? Sample()
    {
        if (_dead) return null;
        if (!_inited) Init();
        if (!Ok) return null;
        var s = new ArcSample();
        try { ReadFreq(s); } catch (Exception ex) { Err("freq", ex); }
        try { ReadPower(s); } catch (Exception ex) { Err("power", ex); }
        try { ReadTemp(s); } catch (Exception ex) { Err("temp", ex); }
        try { ReadIgcl(s); } catch (Exception ex) { Err("igcl", ex); }
        if (s.Mhz != null && ++_good == 3) { ClearGuard(); D("защитный файл снят: 3 успешных замера"); }
        if (!_logged && (s.Mhz != null || s.Watts != null))
        {
            _logged = true;
            D($"первый замер: частота={s.Mhz}, запрос={s.ReqMhz}, мощность={s.Watts}, темп={s.Temp}, throttle=0x{s.Throttle:X}");
        }
        return s;
    }

    void ReadFreq(ArcSample s)
    {
        if (_freq == IntPtr.Zero) return;
        Marshal.WriteInt32(_stateBuf, 0, _stateStype);
        Marshal.WriteInt64(_stateBuf, 8, 0);
        if (ArcNative.zesFrequencyGetState(_freq, _stateBuf) != 0) return;
        double actual = Dbl(_stateBuf, 48), req = Dbl(_stateBuf, 24);
        if (Freq(actual)) s.Mhz = Math.Round(actual);
        if (Freq(req)) s.ReqMhz = Math.Round(req);
        s.Throttle = (uint)Marshal.ReadInt32(_stateBuf, 56);
        s.HasThrottle = s.Mhz != null;
    }

    void ReadPower(ArcSample s)
    {
        for (int i = 0; i < _pwr.Length && i < 4; i++)
        {
            if (ArcNative.zesPowerGetEnergyCounter(_pwr[i], _cntBuf) != 0) continue;
            ulong e = (ulong)Marshal.ReadInt64(_cntBuf, 0), t = (ulong)Marshal.ReadInt64(_cntBuf, 8);
            if (_prev.TryGetValue(i, out var p) && t > p.T && e >= p.E)
            {
                double w = (double)(e - p.E) / (t - p.T); // мкДж / мкс = Вт
                if (_powLogs++ < 8) D($"power[{i}] = {w:0.00} Вт");
                if (i == 0 && w >= 0 && w < 300) s.Watts = Math.Round(w, 1);
            }
            _prev[i] = (e, t);
        }
    }

    void ReadTemp(ArcSample s)
    {
        if (_temp == IntPtr.Zero) return;
        if (ArcNative.zesTemperatureGetState(_temp, out var t) == 0 && t > 10 && t < 125) s.Temp = Math.Round(t);
    }

    void ReadIgcl(ArcSample s)
    {
        if (_igDev == IntPtr.Zero) return;
        Zero(_igBuf, 2048);
        Marshal.WriteInt32(_igBuf, 0, _igSize);
        Marshal.WriteByte(_igBuf, 4, (byte)_igVer);
        if (ArcNative.ctlPowerTelemetryGet(_igDev, _igBuf) != 0) return;

        double? ts = null, en = null, mhz = null, tmp = null;
        for (int i = 0; i < 12; i++)
        {
            int o = 8 + 24 * i;
            if (Marshal.ReadByte(_igBuf, o) == 0) continue;
            int units = Marshal.ReadInt32(_igBuf, o + 4), type = Marshal.ReadInt32(_igBuf, o + 8);
            double v = Item(_igBuf, o + 16, type);
            switch (units)
            {
                case 7 when ts == null: ts = v; break;   // секунды
                case 6 when en == null: en = v; break;   // джоули
                case 0 when mhz == null: mhz = v; break; // МГц
                case 5 when tmp == null: tmp = v; break; // °C
            }
        }
        if (en.HasValue && ts.HasValue)
        {
            if (_igPrevE >= 0 && ts > _igPrevT && en >= _igPrevE && s.Watts == null)
            {
                double w = (en.Value - _igPrevE) / (ts.Value - _igPrevT);
                if (w >= 0 && w < 300) s.Watts = Math.Round(w, 1);
            }
            _igPrevE = en.Value; _igPrevT = ts.Value;
        }
        if (s.Mhz == null && mhz.HasValue && Freq(mhz.Value) && mhz.Value > 0) s.Mhz = Math.Round(mhz.Value);
        if (s.Temp == null && tmp.HasValue && tmp > 10 && tmp < 125) s.Temp = Math.Round(tmp.Value);
        if (!s.HasThrottle)
        {
            // gpuPowerLimited, gpuTemperatureLimited, gpuCurrentLimited идут сразу после 8 элементов телеметрии
            byte pw = Marshal.ReadByte(_igBuf, 200), th = Marshal.ReadByte(_igBuf, 201), cu = Marshal.ReadByte(_igBuf, 202);
            if (pw <= 1 && th <= 1 && cu <= 1 && s.Mhz != null)
            {
                s.Throttle = (uint)((pw != 0 ? 1 : 0) | (cu != 0 ? 4 : 0) | (th != 0 ? 8 : 0));
                s.HasThrottle = true;
            }
        }
    }

    public void Dispose() { _dead = true; } // буферы не освобождаем: опрос может идти в другом потоке
}
