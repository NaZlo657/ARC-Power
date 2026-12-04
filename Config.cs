using System.Text.Json;

namespace ArcPower;

static class Defs
{
    static readonly Guid Proc = new("54533251-82be-4824-96c1-47b60b740d00");
    static readonly Guid Gfx  = new("44f3beca-a7c0-460e-9df2-bb8b99e0cba6");
    static readonly Guid Pci  = new("501a4d13-42af-4429-9fd1-a8218c268e20");
    static readonly Guid Wifi = new("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1");

    static (Guid Sub, Guid Id) D(Guid sub, string id) => (sub, new Guid(id));

    /// <summary>Ключ → (подгруппа, GUID настройки). Class 0 = слабые ядра (E/LP-E), Class 1 = P-ядра.</summary>
    public static readonly Dictionary<string, (Guid Sub, Guid Id)> Map = new()
    {
        ["EPP0"]   = D(Proc, "36687f9e-e3a5-4dbf-b1dc-15eb381c6863"),
        ["EPP1"]   = D(Proc, "36687f9e-e3a5-4dbf-b1dc-15eb381c6864"),
        ["FMAX0"]  = D(Proc, "75b0ae3f-bce0-45a7-8c89-c9611c25e100"),
        ["FMAX1"]  = D(Proc, "75b0ae3f-bce0-45a7-8c89-c9611c25e101"),
        ["TMIN0"]  = D(Proc, "893dee8e-2bef-41e0-89c6-b55d0929964c"),
        ["TMIN1"]  = D(Proc, "893dee8e-2bef-41e0-89c6-b55d0929964d"),
        ["TMAX0"]  = D(Proc, "bc5038f7-23e0-4960-96da-33abaf5935ec"),
        ["TMAX1"]  = D(Proc, "bc5038f7-23e0-4960-96da-33abaf5935ed"),
        ["CORES0"] = D(Proc, "0cc5b647-c1df-4637-891a-dec35c318583"),
        ["CORES1"] = D(Proc, "0cc5b647-c1df-4637-891a-dec35c318584"),
        ["BOOST"]  = D(Proc, "be337238-0d82-4146-a960-4f3749d470c7"),
        ["HETERO"] = D(Proc, "7f2f5cfa-f10c-4823-b5e1-e93ae85f46b5"),
        ["SCHED"]  = D(Proc, "93b8b6dc-0698-4d1c-9ee4-0644e900c85d"),
        ["COOL"]   = D(Proc, "94d3a615-a899-4ac5-ae2b-e4d8f634367f"),
        ["IGFX"]   = D(Gfx,  "3619c3f2-afb2-4afc-b0e9-e7fef372de36"),
        ["ASPM"]   = D(Pci,  "ee12f906-d277-404b-b6da-e5fa1a576df5"),
        ["WIFI"]   = D(Wifi, "12bbebe6-58d6-4636-95bb-3217ef867c1a"),
    };
}

sealed class Profile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Ac { get; set; }
    /// <summary>true = Windows Overlay "Best Power Efficiency", иначе "Balanced".</summary>
    public bool EfficiencyOverlay { get; set; }
    /// <summary>battery | laptop | gamepad | chip | sliders</summary>
    public string Icon { get; set; } = "";
    /// <summary>Профиль создан пользователем: включается вручную или привязкой к программе.</summary>
    public bool Custom { get; set; }
    public Dictionary<string, uint> V { get; set; } = new();
}

/// <summary>Игра или программа, для которой при запуске включается свой профиль.</summary>
sealed class AppEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    /// <summary>Имя процесса без .exe</summary>
    public string Exe { get; set; } = "";
    public string Path { get; set; } = "";
    /// <summary>steam | epic | rockstar | manual</summary>
    public string Source { get; set; } = "manual";
    public int SteamId { get; set; }
    public string? Icon { get; set; }
    public string ProfileAc { get; set; } = "AC-1";
    public string ProfileDc { get; set; } = "DC-2";
    /// <summary>Игра: включает приоритет, приглушение фона и оверлей. Программа: только профиль.</summary>
    public bool IsGame { get; set; } = true;
}

sealed class Config
{
    public List<Profile> Profiles { get; set; } = new();
    public List<AppEntry> Apps { get; set; } = new();
    public List<string> Background { get; set; } = new()
    {
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi",
        "steamwebhelper", "EpicWebHelper", "OneDrive", "ms-teams", "Teams",
        "esrv_svc", "SearchIndexer", "Widgets", "WidgetService", "PhoneExperienceHost", "YourPhone"
    };
    public bool Auto { get; set; } = true;
    public bool GameDetect { get; set; } = true;
    public bool BoostBackground { get; set; } = true;
    public bool BoostGame { get; set; } = true;
    public bool Hz60OnBattery { get; set; } = true;
    public int HzHigh { get; set; }
    public OverlayCfg Overlay { get; set; } = new();
    public bool LiteUi { get; set; }
    public bool ArcNative { get; set; } = true;
    /// <summary>Цветовая схема: intel, graphite, violet, emerald, ember.</summary>
    public string Theme { get; set; } = "intel";
    public string AccentCustom { get; set; } = "#00A8FF";
    /// <summary>Язык интерфейса (ru, en или пользовательский locale code).</summary>
    public string UiLanguage { get; set; } = "en";
    /// <summary>Словарь UI-перевода для нативного меню, оверлея и резервного старта до загрузки WebView.</summary>
    public Dictionary<string, string> UiTranslations { get; set; } = DefaultUiTranslations();

    static Dictionary<string, string> DefaultUiTranslations() => new(StringComparer.Ordinal)
    {
        ["Открыть ARC Power"] = "Open ARC Power", ["Сеть"] = "AC power", ["Батарея"] = "Battery", ["игра"] = "game",
        ["Автопереключение профилей"] = "Automatic profile switching",
        ["Автопрофили для игр и программ"] = "Automatic profiles for games and apps", ["Оверлей"] = "Overlay", ["Выход"] = "Exit",
        ["Автономность / Офис"] = "Battery life / Office",
        ["Мобильная производительность"] = "Mobile performance", ["Мобильные игры"] = "Mobile gaming",
        ["Игры (Arc iGPU)"] = "Gaming (Arc iGPU)", ["Игры от сети"] = "Gaming on AC",
        ["Работа / Код / ИИ / Рендер"] = "Work / Code / AI / Rendering",
        ["Время кадра"] = "Frame time", ["ЦП загрузка"] = "CPU usage", ["ЦП частота"] = "CPU clock",
        ["ЦП темп."] = "CPU temp.", ["ЦП мощность"] = "CPU power", ["ГП загрузка"] = "GPU usage",
        ["ГП частота"] = "GPU clock", ["ГП мощность"] = "GPU power", ["ГП лимит"] = "GPU limit",
        ["Профиль"] = "Profile", ["средняя мощность"] = "average power",
        ["пиковая мощность"] = "peak power", ["ток"] = "current", ["температура"] = "temperature",
        ["блок питания"] = "power supply", ["нет"] = "none", ["мс"] = "ms", ["МГц"] = "MHz", ["Вт"] = "W",
        ["Ошибка: "] = "Error: ", ["Не удалось сделать бэкап схем: "] = "Could not back up power plans: ",
        ["Не удалось запустить интерфейс (нужен Microsoft Edge WebView2 Runtime):"] = "Could not start the interface (Microsoft Edge WebView2 Runtime is required):",
        ["н/д"] = "n/a"
    };
    public CalibResult? Calib { get; set; }
    public Dictionary<string, string?> TweakBackup { get; set; } = new();
    public string AcDefault { get; set; } = "AC-2";
    public string DcDefault { get; set; } = "DC-1";
    public string OriginalScheme { get; set; } = "";
    public bool BackupDone { get; set; }

    static readonly string _dir = InitDir();
    public static string Dir => _dir;
    public static string FilePath => Path.Combine(Dir, "config.json");
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    /// <summary>Папка данных. Если осталась папка старой версии (TecnoPower), переносим её содержимое.</summary>
    static string InitDir()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        var nw = Path.Combine(root, "ArcPower");
        try
        {
            var old = Path.Combine(root, "TecnoPower");
            if (!Directory.Exists(nw) && Directory.Exists(old)) Directory.Move(old, nw);
        }
        catch { }
        return nw;
    }

    public static Config Load()
    {
        Config c;
        try { c = File.Exists(FilePath) ? JsonSerializer.Deserialize<Config>(File.ReadAllText(FilePath)) ?? new() : new(); }
        catch { c = new(); }
        c.UiTranslations ??= DefaultUiTranslations();
        if (string.IsNullOrWhiteSpace(c.UiLanguage)) c.UiLanguage = "en";
        // Добавляем недостающие стандартные профили, не трогая настроенные пользователем.
        foreach (var d in Defaults())
            if (!c.Profiles.Any(p => p.Id == d.Id)) c.Profiles.Add(d);
        c.Save();
        return c;
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Opt));
    }

    static Profile P(string id, string name, bool ac, bool eff, List<(string, uint)> v) => new()
    {
        Id = id, Name = name, Ac = ac, EfficiencyOverlay = eff, V = v.ToDictionary(x => x.Item1, x => x.Item2),
        Icon = id switch { "DC-1" => "battery", "DC-2" => "laptop", "AC-1" => "gamepad", "AC-2" => "chip", _ => "sliders" }
    };

    /// <summary>Значения профилей считаются от базовой частоты процессора этого ноутбука, а не зашиты под одну модель.
    /// Для не-гибридных процессоров настройки «слабых» ядер повторяют настройки основных.</summary>
    public static List<Profile> Defaults()
    {
        var hw = Hardware.Current;
        int b = hw.BaseMhz;
        uint F(double k) => (uint)(Math.Round(b * k / 100.0) * 100);
        bool hy = hw.Hybrid;

        List<(string, uint)> Finish(List<(string, uint)> l)
        {
            if (!hy)
            {
                foreach (var key in new[] { "TMIN", "EPP", "FMAX", "CORES" })
                {
                    var one = l.FirstOrDefault(x => x.Item1 == key + "1");
                    l.RemoveAll(x => x.Item1 == key + "0");
                    if (one.Item1 != null) l.Add((key + "0", one.Item2));
                }
                l.RemoveAll(x => x.Item1 == "HETERO" || x.Item1 == "SCHED");
            }
            return l;
        }

        return new List<Profile>
        {
            P("DC-1", "Автономность / Офис", false, true, Finish(new()
            {
                ("TMIN0", 5), ("TMIN1", 5), ("CORES0", 0), ("CORES1", 0), ("EPP0", 75), ("EPP1", 80), ("BOOST", 3),
                ("FMAX1", F(0.88)), ("HETERO", 4), ("SCHED", 4), ("IGFX", 0), ("ASPM", 2), ("WIFI", 3)
            })),
            P("DC-2", "Мобильная производительность", false, false, Finish(new()
            {
                ("TMIN0", 5), ("TMIN1", 5), ("CORES0", 10), ("CORES1", 0), ("EPP0", 60), ("EPP1", 75), ("BOOST", 3),
                ("FMAX1", F(0.80)), ("IGFX", 1), ("ASPM", 2)
            })),
            P("AC-1", "Игры (Arc iGPU)", true, false, Finish(new()
            {
                ("TMIN0", 5), ("TMIN1", 5), ("CORES0", 15), ("CORES1", 0), ("EPP0", 50), ("EPP1", 65), ("BOOST", 3),
                ("FMAX0", F(0.96)), ("FMAX1", F(1.20)), ("IGFX", 2), ("ASPM", 2), ("COOL", 1)
            })),
            P("AC-2", "Работа / Код / ИИ / Рендер", true, false, Finish(new()
            {
                ("TMIN0", 5), ("TMIN1", 5), ("CORES0", 15), ("EPP0", 20), ("EPP1", 20), ("BOOST", 4),
                ("FMAX0", 0), ("FMAX1", 0), ("IGFX", 2)
            })),
        };
    }
}

sealed class OverlayCfg
{
    public bool Enabled { get; set; }
    public bool OnlyInGame { get; set; }
    /// <summary>0 = левый верх, 1 = правый верх, 2 = левый низ, 3 = правый низ</summary>
    public int Corner { get; set; }
    public int Scale { get; set; } = 100;
    public int Opacity { get; set; } = 80;
    /// <summary>black | gray</summary>
    public string Bg { get; set; } = "black";
    public List<string> Items { get; set; } = new() { "fps", "low1", "cpu", "gpu", "gmhz", "gw", "glim", "bat" };
    /// <summary>Ключи датчиков HWiNFO («Группа|Метка»), добавленные пользователем (необязательный источник).</summary>
    public List<string> Hw { get; set; } = new();
}
