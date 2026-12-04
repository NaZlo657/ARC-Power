using Microsoft.Win32;
using System.Diagnostics;

namespace ArcPower;

abstract class Tweak
{
    public string Id = "", Title = "", Desc = "";
    public string? Note;
    public virtual bool Available => true;
    public abstract bool HasBackup { get; }
    public abstract bool IsOn();
    public abstract void Set(bool on);
}

/// <summary>DWORD-значения реестра. Оригиналы сохраняются в config.json и возвращаются при выключении.</summary>
sealed class RegTweak : Tweak
{
    public sealed record Entry(RegistryKey Root, string Path, string Name, int On, bool AbsentIsOn = false);

    readonly Entry[] _e;
    readonly Config _c;

    public RegTweak(Config c, string id, string title, string desc, params Entry[] e)
    {
        _c = c; Id = id; Title = title; Desc = desc; _e = e;
    }

    static object? Read(Entry e) { using var k = e.Root.OpenSubKey(e.Path); return k?.GetValue(e.Name); }
    string BK(Entry e) => $"{Id}|{e.Path}|{e.Name}";

    public override bool HasBackup => _e.Any(e => _c.TweakBackup.ContainsKey(BK(e)));

    public override bool IsOn() => _e.All(e =>
    {
        var v = Read(e);
        return v == null ? e.AbsentIsOn : Convert.ToInt32(v) == e.On;
    });

    public override void Set(bool on)
    {
        foreach (var e in _e)
        {
            using var k = e.Root.CreateSubKey(e.Path);
            if (on)
            {
                if (!_c.TweakBackup.ContainsKey(BK(e))) _c.TweakBackup[BK(e)] = Read(e)?.ToString();
                k.SetValue(e.Name, e.On, RegistryValueKind.DWord);
            }
            else
            {
                if (_c.TweakBackup.TryGetValue(BK(e), out var old) && old != null)
                    k.SetValue(e.Name, int.Parse(old), RegistryValueKind.DWord);
                else
                    k.DeleteValue(e.Name, false);
                _c.TweakBackup.Remove(BK(e));
            }
        }
        _c.Save();
    }
}

/// <summary>Тип запуска службы Windows (через sc.exe). Исходный тип сохраняется.</summary>
sealed class SvcTweak : Tweak
{
    readonly Config _c;
    readonly string _svc;

    public SvcTweak(Config c, string id, string title, string desc, string svc)
    {
        _c = c; Id = id; Title = title; Desc = desc; _svc = svc;
    }

    string BK => "svc:" + Id;
    int Start()
    {
        using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{_svc}");
        var v = k?.GetValue("Start");
        return v == null ? -1 : Convert.ToInt32(v);
    }

    public override bool Available => Start() >= 0;
    public override bool HasBackup => _c.TweakBackup.ContainsKey(BK);
    public override bool IsOn() => Start() == 4;

    public override void Set(bool on)
    {
        if (on)
        {
            if (!_c.TweakBackup.ContainsKey(BK)) _c.TweakBackup[BK] = Start().ToString();
            Sc($"config {_svc} start= disabled");
            Sc($"stop {_svc}");
        }
        else
        {
            int orig = 2;
            if (_c.TweakBackup.TryGetValue(BK, out var o) && int.TryParse(o, out var n)) orig = n;
            Sc($"config {_svc} start= {(orig == 3 ? "demand" : "auto")}");
            if (orig != 3) Sc($"start {_svc}");
            _c.TweakBackup.Remove(BK);
        }
        _c.Save();
    }

    static void Sc(string args)
    {
        using var p = Process.Start(new ProcessStartInfo("sc.exe", args) { CreateNoWindow = true, UseShellExecute = false });
        p?.WaitForExit(10000);
    }
}

static class Tweaks
{
    public static List<Tweak> All { get; private set; } = new();

    public static void Init(Config c)
    {
        All = new()
        {
            new RegTweak(c, "gamemode", "Игровой режим Windows",
                "Windows отдаёт запущенной игре больше ресурсов и ограничивает фоновые задачи. Обычно включён по умолчанию.",
                new RegTweak.Entry(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, true),
                new RegTweak.Entry(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, true)),

            new RegTweak(c, "gamedvr", "Отключить фоновую запись игры",
                "Xbox Game Bar постоянно записывает последние секунды игры, чтобы сохранить клип. Если вы не снимаете клипы этой функцией, отключение освобождает видеокарту и память.",
                new RegTweak.Entry(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0),
                new RegTweak.Entry(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0)),

            new SvcTweak(c, "esrv", "Остановить фоновую службу Intel Energy Server",
                "Служба ESRV_SVC собирает данные об энергопотреблении для утилит Intel (Driver & Support Assistant, отчёты об использовании) и периодически нагружает процессор. Если эти утилиты вам не нужны, её можно отключить, а включить обратно можно в любой момент.",
                "ESRV_SVC_QUEENCREEK") { Note = "Драйвер видеокарты и службы управления температурой Intel (DTT) не затрагиваются." },
        };
    }

    public static void RevertAll()
    {
        foreach (var t in All)
            if (t.Available && t.HasBackup) t.Set(false);
    }
}

/// <summary>Только чтение: что в системе влияет на производительность. Ничего не меняется.</summary>
static class Diag
{
    static bool Running(string name)
    {
        var a = Process.GetProcessesByName(name);
        bool r = a.Length > 0;
        foreach (var p in a) p.Dispose();
        return r;
    }

    public static List<object> Read()
    {
        var l = new List<object>();

        var hv = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", null);
        bool hvOn = hv != null && Convert.ToInt32(hv) == 1;
        l.Add(new
        {
            id = "hvci", label = "Целостность памяти (VBS / HVCI)", value = hvOn ? "включена" : "выключена",
            level = hvOn ? "warn" : "ok",
            hint = hvOn ? "В играх может стоить несколько процентов FPS. Это защита, отключай только осознанно: Безопасность Windows → Безопасность устройства → Изоляция ядра." : ""
        });

        var hw = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", null);
        int hws = hw == null ? 0 : Convert.ToInt32(hw);
        l.Add(new
        {
            id = "hags", label = "Аппаратное планирование GPU (HAGS)",
            value = hws == 2 ? "включено" : hws == 1 ? "выключено" : "по умолчанию",
            level = "info", hint = "Меняется в Параметры → Дисплей → Графика. Эффект зависит от игры, универсального совета нет."
        });

        bool dtt = Running("ipfsvc") || Running("dptftcs");
        l.Add(new
        {
            id = "dtt", label = "Intel DTT / IPF", value = dtt ? "работает" : "не найден",
            level = dtt ? "ok" : "warn",
            hint = "Не отключай: без него прошивка может уйти в аварийный лимит мощности."
        });

        bool tecno = Running("TecnoPcManager");
        l.Add(new
        {
            id = "tecno", label = "Tecno PC Manager", value = tecno ? "запущен" : "не запущен",
            level = tecno ? "warn" : "ok",
            hint = tecno ? "Может перебивать схему питания. Закрой его на время тестов." : "",
            action = tecno ? "killTecno" : null
        });

        l.Add(new { id = "overlay", label = "Windows Power Mode (overlay)", value = TrayApp.OverlayName(),
            level = TrayApp.OverlayName().StartsWith("Best Performance") ? "warn" : "ok",
            hint = TrayApp.OverlayName().StartsWith("Best Performance") ? "Этот режим сбрасывает EPP в 0 и ломает профили." : "" });

        return l;
    }
}
