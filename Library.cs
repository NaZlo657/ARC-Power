using System.Diagnostics;
using System.Drawing.Imaging;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ArcPower;

/// <summary>Поиск установленных игр (Steam, Epic Games, Rockstar), иконки exe и обложки из каталога Steam.</summary>
static class Library
{
    static readonly HttpClient Http = MakeHttp();

    static HttpClient MakeHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("ARC-Power/1.0");
        return h;
    }

    static readonly string[] SkipExe =
    {
        "unins", "crash", "redist", "dxsetup", "setup", "uninstall", "unitycrash", "easyanticheat", "beservice",
        "crashpad", "dotnet", "oalinst", "vc_redist", "installer", "updater", "launcherhelper", "notification"
    };

    static bool SkipName(string name) =>
        name.Contains("Steamworks", StringComparison.OrdinalIgnoreCase) || name.Contains("Redistributable", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Proton", StringComparison.OrdinalIgnoreCase) || name.Contains("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase);

    static string Norm(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    // ------------------------------------------------------------ добавление вручную
    public static AppEntry FromExe(string path, bool game)
    {
        string name = "";
        try
        {
            var vi = FileVersionInfo.GetVersionInfo(path);
            name = (vi.ProductName ?? "").Trim();
            if (name == "") name = (vi.FileDescription ?? "").Trim();
        }
        catch { }
        if (name == "") name = System.IO.Path.GetFileNameWithoutExtension(path);
        return new AppEntry
        {
            Name = name, Exe = System.IO.Path.GetFileNameWithoutExtension(path), Path = path, Source = "manual",
            IsGame = game, ProfileAc = game ? "AC-1" : "AC-2", ProfileDc = game ? "DC-2" : "DC-1", Icon = IconData(path)
        };
    }

    public static string? IconData(string path)
    {
        try
        {
            using var ic = Icon.ExtractAssociatedIcon(path);
            if (ic == null) return null;
            using var bmp = ic.ToBitmap();
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }
        catch { return null; }
    }

    /// <summary>Иконка и идентификатор Steam (для обложки) подтягиваются в фоне.</summary>
    public static async Task EnrichAsync(AppEntry a)
    {
        if (a.Icon == null && a.Path != "" && File.Exists(a.Path)) a.Icon = IconData(a.Path);
        if (a.SteamId == 0 && a.IsGame) a.SteamId = await LookupSteamId(a.Name);
    }

    public static async Task<int> LookupSteamId(string name)
    {
        try
        {
            var url = "https://store.steampowered.com/api/storesearch/?term=" + Uri.EscapeDataString(name) + "&l=english&cc=us";
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
            if (!doc.RootElement.TryGetProperty("items", out var items) || items.GetArrayLength() == 0) return 0;
            string want = Norm(name);
            int first = 0;
            string firstName = "";
            foreach (var it in items.EnumerateArray())
            {
                int id = it.GetProperty("id").GetInt32();
                string nm = it.TryGetProperty("name", out var nn) ? nn.GetString() ?? "" : "";
                if (first == 0) { first = id; firstName = nm; }
                if (Norm(nm) == want) return id;
            }
            string fn = Norm(firstName);
            return fn.Length > 2 && (fn.Contains(want) || want.Contains(fn)) ? first : 0;
        }
        catch { return 0; }
    }

    // ------------------------------------------------------------ сканирование библиотек
    public static List<AppEntry> Scan()
    {
        var list = new List<AppEntry>();
        try { ScanSteam(list); } catch (Exception ex) { Log.Error("scan-steam", ex); }
        try { ScanEpic(list); } catch (Exception ex) { Log.Error("scan-epic", ex); }
        try { ScanRockstar(list); } catch (Exception ex) { Log.Error("scan-rockstar", ex); }
        return list.Where(x => x.Exe != "")
            .GroupBy(x => x.Exe.ToLowerInvariant()).Select(g => g.First())
            .OrderBy(x => x.Name).ToList();
    }

    static string[] SafeDirs(string dir)
    {
        try { return Directory.GetDirectories(dir); } catch { return Array.Empty<string>(); }
    }

    static string? FindExe(string dir, string hint)
    {
        if (!Directory.Exists(dir)) return null;
        var files = new List<FileInfo>();
        try { files.AddRange(new DirectoryInfo(dir).GetFiles("*.exe", SearchOption.TopDirectoryOnly)); } catch { }
        if (files.Count == 0)
        {
            foreach (var sub in SafeDirs(dir))
            {
                try { files.AddRange(new DirectoryInfo(sub).GetFiles("*.exe", SearchOption.TopDirectoryOnly)); } catch { }
            }
        }
        files = files.Where(f => !SkipExe.Any(sk => f.Name.Contains(sk, StringComparison.OrdinalIgnoreCase))).ToList();
        if (files.Count == 0) return null;
        string key = Norm(hint);
        var best = files.FirstOrDefault(f =>
        {
            string nn = Norm(System.IO.Path.GetFileNameWithoutExtension(f.Name));
            return key.Length > 2 && nn.Length > 2 && (key.Contains(nn) || nn.Contains(key));
        });
        return (best ?? files.OrderByDescending(f => f.Length).First()).FullName;
    }

    static void ScanSteam(List<AppEntry> list)
    {
        string? root = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (string.IsNullOrEmpty(root))
        {
            const string def = @"C:\Program Files (x86)\Steam";
            if (Directory.Exists(def)) root = def;
        }
        if (string.IsNullOrEmpty(root)) return;
        root = root.Replace('/', '\\');

        var libs = new List<string> { root };
        var vdf = System.IO.Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf))
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                libs.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
        }

        foreach (var lib in libs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var apps = System.IO.Path.Combine(lib, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var acf in Directory.GetFiles(apps, "appmanifest_*.acf"))
            {
                var txt = File.ReadAllText(acf);
                string Get(string key)
                {
                    var mm = Regex.Match(txt, "\"" + key + "\"\\s+\"([^\"]*)\"");
                    return mm.Success ? mm.Groups[1].Value : "";
                }
                string name = Get("name"), dir = Get("installdir");
                if (name == "" || dir == "" || SkipName(name)) continue;
                int.TryParse(Get("appid"), out var id);
                var exe = FindExe(System.IO.Path.Combine(apps, "common", dir), name);
                if (exe == null) continue;
                list.Add(new AppEntry { Name = name, Exe = System.IO.Path.GetFileNameWithoutExtension(exe), Path = exe, Source = "steam", SteamId = id });
            }
        }
    }

    static void ScanEpic(List<AppEntry> list)
    {
        var dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.item"))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(f));
                var r = doc.RootElement;
                string P(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
                string name = P("DisplayName"), loc = P("InstallLocation"), launch = P("LaunchExecutable");
                if (name == "" || loc == "" || launch == "") continue;
                var exe = System.IO.Path.Combine(loc, launch);
                if (!File.Exists(exe)) continue;
                list.Add(new AppEntry { Name = name, Exe = System.IO.Path.GetFileNameWithoutExtension(exe), Path = exe, Source = "epic" });
            }
            catch { }
        }
    }

    static void ScanRockstar(List<AppEntry> list)
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Rockstar Games");
        if (key == null) return;
        foreach (var sub in key.GetSubKeyNames())
        {
            if (sub.Contains("Launcher", StringComparison.OrdinalIgnoreCase) || sub.Contains("Social", StringComparison.OrdinalIgnoreCase)) continue;
            using var k = key.OpenSubKey(sub);
            var folder = k?.GetValue("InstallFolder") as string;
            if (string.IsNullOrEmpty(folder)) continue;
            var exe = FindExe(folder, sub);
            if (exe != null)
                list.Add(new AppEntry { Name = sub, Exe = System.IO.Path.GetFileNameWithoutExtension(exe), Path = exe, Source = "rockstar" });
        }
    }
}
