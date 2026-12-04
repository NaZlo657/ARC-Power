using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace ArcPower;

sealed class DxvkInstall
{
    public string AppId { get; set; } = "";
    public string Dir { get; set; } = "";
    public string Version { get; set; } = "";
    public string Api { get; set; } = "";
    public List<string> Files { get; set; } = new();
    public List<string> Backups { get; set; } = new();
}

sealed class DxvkProbe
{
    public string Api = "unknown";   // dx9 | dx11 | dx12 | unknown
    public bool X64 = true;
    public string? AntiCheat;
    public string? Error;
}

/// <summary>Vulkan-слой DXVK (github.com/doitsujin/dxvk): подменяет DLL DirectX 9/10/11 в папке игры, чтобы игра работала через Vulkan.
/// Оригинальные файлы сохраняются, удаление возвращает их. Архив скачивается напрямую с GitHub, внутри программы он не хранится.</summary>
static class Dxvk
{
    static string Root => Path.Combine(Config.Dir, "dxvk");
    static string ManifestPath => Path.Combine(Root, "installs.json");
    static readonly HttpClient Http = MakeHttp();
    static List<DxvkInstall>? _cache;

    static HttpClient MakeHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("ARC-Power/1.0");
        return h;
    }

    // ------------------------------------------------------------ Vulkan в драйвере
    [DllImport("vulkan-1.dll")] static extern int vkEnumerateInstanceVersion(out uint version);
    static string? _vk;
    static bool _vkDone;

    public static string? VulkanVersion()
    {
        if (_vkDone) return _vk;
        _vkDone = true;
        try
        {
            if (vkEnumerateInstanceVersion(out var v) == 0) _vk = $"{v >> 22}.{(v >> 12) & 0x3FF}.{v & 0xFFF}";
        }
        catch (EntryPointNotFoundException) { _vk = "1.0.0"; }
        catch (Exception) { _vk = null; }
        return _vk;
    }

    public static bool Vulkan13()
    {
        var v = VulkanVersion();
        if (v == null) return false;
        var p = v.Split('.');
        return int.TryParse(p[0], out var ma) && int.TryParse(p[1], out var mi) && (ma > 1 || (ma == 1 && mi >= 3));
    }

    // ------------------------------------------------------------ список установок
    public static List<DxvkInstall> Load()
    {
        if (_cache != null) return _cache;
        try { _cache = File.Exists(ManifestPath) ? JsonSerializer.Deserialize<List<DxvkInstall>>(File.ReadAllText(ManifestPath)) ?? new() : new(); }
        catch { _cache = new(); }
        return _cache;
    }

    static void Save(List<DxvkInstall> all)
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(ManifestPath, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
        _cache = all;
    }

    // ------------------------------------------------------------ проверка игры
    static readonly string[] AcDirs = { "BattlEye", "EasyAntiCheat", "EasyAntiCheat_EOS", "XIGNCODE", "GameGuard", "nProtect", "Vanguard", "PunkBuster" };
    static readonly string[] AcFiles = { "BEService.exe", "BEService_x64.exe", "EasyAntiCheat.exe", "EasyAntiCheat_EOS.exe", "EasyAntiCheat_Launcher.exe", "PnkBstrA.exe" };

    static string? FindAntiCheat(string dir)
    {
        var parent = Path.GetDirectoryName(dir);
        foreach (var d in new[] { dir, parent })
        {
            if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
            foreach (var n in AcDirs)
                if (Directory.Exists(Path.Combine(d, n))) return n;
            foreach (var f in AcFiles)
                if (File.Exists(Path.Combine(d, f))) return f;
        }
        return null;
    }

    public static DxvkProbe Probe(string exe)
    {
        var r = new DxvkProbe();
        try
        {
            using var fs = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var head = new byte[64];
            fs.Read(head, 0, head.Length);
            int pe = BitConverter.ToInt32(head, 0x3C);
            if (pe > 0)
            {
                fs.Position = pe + 4;
                var mb = new byte[2];
                fs.Read(mb, 0, 2);
                r.X64 = BitConverter.ToUInt16(mb, 0) != 0x14C;
            }
            fs.Position = 0;
            bool d12 = false, d11 = false, d10 = false, d9 = false;
            var buf = new byte[1 << 20];
            int keep = 0;
            while (true)
            {
                int got = fs.Read(buf, keep, buf.Length - keep);
                if (got <= 0) break;
                int total = keep + got;
                var text = Encoding.Latin1.GetString(buf, 0, total);
                d12 |= text.Contains("d3d12.dll", StringComparison.OrdinalIgnoreCase);
                d11 |= text.Contains("d3d11.dll", StringComparison.OrdinalIgnoreCase);
                d10 |= text.Contains("d3d10core.dll", StringComparison.OrdinalIgnoreCase);
                d9 |= text.Contains("d3d9.dll", StringComparison.OrdinalIgnoreCase);
                keep = Math.Min(16, total);
                Buffer.BlockCopy(buf, total - keep, buf, 0, keep);
            }
            r.Api = d12 ? "dx12" : (d11 || d10) ? "dx11" : d9 ? "dx9" : "unknown";
        }
        catch (Exception ex) { r.Error = ex.Message; }
        r.AntiCheat = FindAntiCheat(Path.GetDirectoryName(exe) ?? "");
        return r;
    }

    // ------------------------------------------------------------ загрузка и установка
    static async Task<(string Dir, string Version)> EnsureLatest(Action<string, int> progress)
    {
        var cache = Path.Combine(Root, "cache");
        Directory.CreateDirectory(cache);
        progress("Проверяю последнюю версию DXVK на GitHub…", 5);
        using var rel = JsonDocument.Parse(await Http.GetStringAsync("https://api.github.com/repos/doitsujin/dxvk/releases/latest"));
        var tag = rel.RootElement.GetProperty("tag_name").GetString() ?? "";
        string? url = null;
        foreach (var asset in rel.RootElement.GetProperty("assets").EnumerateArray())
        {
            var nm = asset.GetProperty("name").GetString() ?? "";
            if (nm.StartsWith("dxvk-") && nm.EndsWith(".tar.gz") && !nm.Contains("native"))
            {
                url = asset.GetProperty("browser_download_url").GetString();
                break;
            }
        }
        if (url == null) throw new InvalidOperationException("В последнем релизе DXVK не найден архив для Windows");
        var ver = tag.TrimStart('v');
        var dest = Path.Combine(cache, "dxvk-" + ver);
        if (Directory.Exists(Path.Combine(dest, "x64"))) return (dest, ver);

        var tgz = Path.Combine(cache, "dxvk-" + ver + ".tar.gz");
        using (var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
        {
            resp.EnsureSuccessStatusCode();
            long len = resp.Content.Headers.ContentLength ?? 0;
            using var src = await resp.Content.ReadAsStreamAsync();
            using var dst = File.Create(tgz);
            var chunk = new byte[81920];
            long done = 0;
            int got;
            while ((got = await src.ReadAsync(chunk, 0, chunk.Length)) > 0)
            {
                await dst.WriteAsync(chunk, 0, got);
                done += got;
                if (len > 0) progress($"Скачиваю DXVK {ver}…", 10 + (int)(done * 60 / len));
            }
        }
        progress("Распаковываю…", 75);
        using (var fs = File.OpenRead(tgz))
        using (var gz = new GZipStream(fs, CompressionMode.Decompress))
            TarFile.ExtractToDirectory(gz, cache, true);
        if (!Directory.Exists(Path.Combine(dest, "x64"))) throw new InvalidOperationException("Архив DXVK имеет неожиданную структуру");
        return (dest, ver);
    }

    public static async Task Install(AppEntry app, Action<string, int> progress)
    {
        if (string.IsNullOrEmpty(app.Path) || !File.Exists(app.Path)) throw new InvalidOperationException("Не найден exe-файл игры");
        progress("Проверяю игру…", 2);
        var probe = Probe(app.Path);
        if (probe.AntiCheat != null)
            throw new InvalidOperationException($"В папке игры найден античит ({probe.AntiCheat}). Замена DLL может привести к блокировке аккаунта, поэтому установка отменена.");
        if (probe.Api == "dx12")
            throw new InvalidOperationException("Игра использует DirectX 12. DXVK работает только с DirectX 9, 10 и 11.");
        if (probe.Api == "unknown")
            throw new InvalidOperationException("Не удалось определить версию DirectX. DXVK поддерживает DirectX 9, 10 и 11.");
        if (!Vulkan13())
            throw new InvalidOperationException("Драйвер видеокарты не сообщает поддержку Vulkan 1.3. Обновите драйвер.");

        var all = Load();
        if (all.Any(x => x.AppId == app.Id)) throw new InvalidOperationException("Для этой игры Vulkan-слой уже установлен.");

        var latest = await EnsureLatest(progress);
        progress("Копирую файлы в папку игры…", 85);
        var gdir = Path.GetDirectoryName(app.Path)!;
        var src = Path.Combine(latest.Dir, probe.X64 ? "x64" : "x32");
        var names = probe.Api == "dx9" ? new[] { "d3d9.dll" } : new[] { "d3d11.dll", "d3d10core.dll", "dxgi.dll" };
        var bdir = Path.Combine(gdir, "ArcPower_backup");
        var inst = new DxvkInstall { AppId = app.Id, Dir = gdir, Version = latest.Version, Api = probe.Api };

        foreach (var n in names)
        {
            var from = Path.Combine(src, n);
            if (!File.Exists(from)) continue;
            var to = Path.Combine(gdir, n);
            if (File.Exists(to))
            {
                Directory.CreateDirectory(bdir);
                File.Copy(to, Path.Combine(bdir, n), true);
                inst.Backups.Add(n);
            }
            File.Copy(from, to, true);
            inst.Files.Add(n);
        }
        if (inst.Files.Count == 0) throw new InvalidOperationException("В архиве DXVK не найдены нужные файлы");
        all.Add(inst);
        Save(all);
        Log.Info("dxvk", $"установлен {latest.Version} для {app.Name} ({probe.Api}, {(probe.X64 ? "x64" : "x86")})");
    }

    public static void Remove(string appId)
    {
        var all = Load();
        var inst = all.FirstOrDefault(x => x.AppId == appId);
        if (inst == null) return;
        var bdir = Path.Combine(inst.Dir, "ArcPower_backup");
        foreach (var f in inst.Files)
        {
            var p = Path.Combine(inst.Dir, f);
            try { if (File.Exists(p)) File.Delete(p); } catch { }
            var b = Path.Combine(bdir, f);
            if (inst.Backups.Contains(f) && File.Exists(b))
            {
                try { File.Copy(b, p, true); File.Delete(b); } catch { }
            }
        }
        try { if (Directory.Exists(bdir) && !Directory.EnumerateFileSystemEntries(bdir).Any()) Directory.Delete(bdir); } catch { }
        all.Remove(inst);
        Save(all);
        Log.Info("dxvk", "удалён для " + appId);
    }
}
