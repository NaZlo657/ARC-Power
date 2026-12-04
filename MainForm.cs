using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ArcPower;

/// <summary>Окно интерфейса: WebView2 + ui/index.html. Создаётся по требованию и полностью выгружается при закрытии.</summary>
sealed class MainForm : Form
{
    static readonly JsonSerializerOptions J = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    readonly TrayApp _app;
    readonly WebView2 _wv = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Themes.Bg };
    bool _ready;
    List<AppEntry> _scan = new();

    public MainForm(TrayApp app)
    {
        _app = app;
        Text = "ARC Power";
        Icon = AppIcon.Get();
        BackColor = Themes.Bg;
        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1600, 900);
        float k = DeviceDpi / 96f;
        MinimumSize = new Size((int)(820 * k), (int)(560 * k));
        Size = new Size((int)(wa.Width * 0.88), (int)(wa.Height * 0.92)); // открывается крупно, а не мелким окном
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(_wv);
        Load += async (_, _) => await InitAsync();
        FormClosed += (_, _) =>
        {
            _app.StateChanged -= Push;
            _app.SnapshotReady -= OnSnap;
            _app.CalibMessage -= OnCalib;
            _wv.Dispose();
            _app.WindowClosed();
        };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SysNative.DarkTitleBar(Handle, Themes.Side, !Themes.IsLight);
    }

    void ApplyTheme()
    {
        BackColor = Themes.Bg;
        _wv.DefaultBackgroundColor = Themes.Bg;
        if (IsHandleCreated) SysNative.DarkTitleBar(Handle, Themes.Side, !Themes.IsLight);
    }

    async Task InitAsync()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Config.Dir, "webview"));
            await _wv.EnsureCoreWebView2Async(env);
            var c = _wv.CoreWebView2;
            c.Settings.AreDefaultContextMenusEnabled = false;
            c.Settings.IsZoomControlEnabled = false;
            c.Settings.IsStatusBarEnabled = false;
            c.SetVirtualHostNameToFolderMapping("arcpower.app", Path.Combine(AppContext.BaseDirectory, "ui"),
                CoreWebView2HostResourceAccessKind.Allow);
            c.WebMessageReceived += (_, e) => OnMessage(e.WebMessageAsJson);
            _app.StateChanged += Push;
            _app.SnapshotReady += OnSnap;
            _app.CalibMessage += OnCalib;
            c.Navigate("https://arcpower.app/index.html");
        }
        catch (Exception ex)
        {
            Log.Error("ui", ex);
            MessageBox.Show(_app.TranslateUi("Не удалось запустить интерфейс (нужен Microsoft Edge WebView2 Runtime):") + "\n" + ex.Message, "ARC Power");
            Close();
        }
    }

    // ---------- C# -> JS ----------
    void Post(object o)
    {
        if (IsDisposed || _wv.CoreWebView2 == null) return;
        _wv.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(o, J));
    }

    void PostUi(object o, bool push = false)
    {
        try { BeginInvoke(new Action(() => { Post(o); if (push) Push(); })); } catch { }
    }

    void Push() { if (_ready) Post(BuildState()); }
    void Toast(string text, string level = "ok") => Post(new { type = "toast", text, level });
    void OnCalib(object o) { if (_ready) Post(o); }

    void OnSnap(Snapshot s)
    {
        if (!_ready) return;
        Post(new
        {
            type = "tel", cpu = s.Cpu, mhz = s.Mhz, gpu = s.Gpu, batW = s.BatW, charging = s.Charging,
            fps = s.Fps, low1 = s.Low1, frameMs = s.FrameMs, fpsProc = s.FpsProc,
            gmhz = s.GMhz, greq = s.GReq, gw = s.GW, gtemp = s.GTemp, cw = s.CW, ct = s.CT, hwOk = s.HwOk, arcOk = s.ArcOk,
            gthr = s.GHasThr ? ArcTelemetry.ThrottleNames(s.GThrottle) : null, fpsHist = s.FpsHist
        });
    }

    object BuildState()
    {
        var c = _app.E.Cfg;
        var o = c.Overlay;
        var rec = _app.Rec;
        var hwc = Hardware.Current;
        var dx = Dxvk.Load();
        var sessions = Directory.Exists(Recorder.Dir)
            ? Directory.GetFiles(Recorder.Dir, "session-*.csv").OrderByDescending(x => x).Take(8)
                .Select(f => new { name = Path.GetFileName(f), kb = new FileInfo(f).Length / 1024 }).ToList()
            : new();
        return new
        {
            type = "state",
            ac = Engine.IsAc(),
            game = _app.Game,
            battery = (int)Math.Round(SystemInformation.PowerStatus.BatteryLifePercent * 100),
            current = _app.E.Current?.Id,
            display = Display.Describe(),
            theme = c.Theme,
            accent = c.AccentCustom,
            autostart = Autostart.Cached,
            hw = new
            {
                cpu = hwc.Cpu, vendor = hwc.Vendor, layout = hwc.Layout, cores = hwc.Cores, logical = hwc.Logical,
                baseMhz = hwc.BaseMhz, sliderMax = hwc.SliderMax, hybrid = hwc.Hybrid, hasBattery = hwc.HasBattery,
                gpu = hwc.Gpu, gpuDriver = hwc.GpuDriver, intelGpu = hwc.IntelGpu, intelCpu = hwc.IntelCpu,
                ramGb = Math.Round(hwc.RamMb / 1024.0)
            },
            cfg = new { auto = c.Auto, gameDetect = c.GameDetect, boostBg = c.BoostBackground, boostGame = c.BoostGame, hz60 = c.Hz60OnBattery, lite = c.LiteUi, arcNative = c.ArcNative },
            ov = new { enabled = o.Enabled, onlyGame = o.OnlyInGame, corner = o.Corner, scale = o.Scale, opacity = o.Opacity, bg = o.Bg, items = o.Items, hw = o.Hw },
            rec = new { on = rec.On, started = rec.On ? new DateTimeOffset(rec.Started).ToUnixTimeMilliseconds() : 0L, label = rec.Label },
            recCards = rec.Cards.Select(q => new { title = q.Title, value = q.Value, unit = q.Unit }).ToList(),
            sessions,
            summary = rec.KeySummary,
            fpsErr = _app.Mx.FpsError,
            arc = new { ok = _app.Mx.Arc.Ok, backend = _app.Mx.Arc.Backend },
            vk = new { version = Dxvk.VulkanVersion(), ok13 = Dxvk.Vulkan13() },
            calib = new { state = _app.Calib.State, running = _app.Calib.Running, message = _app.Calib.Message, result = _app.Calib.Result },
            profiles = c.Profiles.Select(p => new { p.Id, p.Name, p.Ac, p.Icon, p.Custom, V = p.V }).ToList(),
            apps = c.Apps.Select(ap => new
            {
                ap.Id, ap.Name, ap.Exe, ap.Path, ap.Source, ap.SteamId, ap.Icon, ap.ProfileAc, ap.ProfileDc, ap.IsGame,
                running = _app.ActiveApp?.Id == ap.Id,
                dxvk = dx.Where(q => q.AppId == ap.Id).Select(q => new { version = q.Version, api = q.Api }).FirstOrDefault()
            }).ToList(),
            background = c.Background,
            throttled = _app.Bg.Names,
            tweaks = Tweaks.All.Select(t => new { t.Id, t.Title, t.Desc, t.Note, on = t.IsOn(), available = t.Available }).ToList(),
            diag = Diag.Read()
        };
    }

    // ---------- JS -> C# ----------
    Profile? Find(string id) => _app.E.Cfg.Profiles.FirstOrDefault(p => p.Id == id);

    static string CleanName(string n)
    {
        n = n.Trim();
        return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n[..^4] : n;
    }

    static void Reveal(string path) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });

    async Task EnrichAsync(AppEntry a)
    {
        try
        {
            await Library.EnrichAsync(a);
            _app.E.Cfg.Save();
            if (!IsDisposed) BeginInvoke(new Action(Push));
        }
        catch (Exception ex) { Log.Error("enrich", ex); }
    }

    void OnMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            string S(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            var cfg = _app.E.Cfg;
            var ov = cfg.Overlay;

            switch (S("cmd"))
            {
                case "setLanguage":
                {
                    var code = S("code");
                    if (code.Length is < 2 or > 16 || !code.All(ch => char.IsAsciiLetter(ch) || ch == '-')) break;
                    var translated = new Dictionary<string, string>(StringComparer.Ordinal);
                    if (r.TryGetProperty("translations", out var pack) && pack.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var item in pack.EnumerateObject())
                        {
                            if (item.Name.Length > 500 || item.Value.ValueKind != JsonValueKind.String) continue;
                            var value = item.Value.GetString();
                            if (value is null || value.Length > 3000) continue;
                            translated[item.Name] = value;
                            if (translated.Count >= 1000) break;
                        }
                    }
                    cfg.UiLanguage = code;
                    cfg.UiTranslations = translated;
                    cfg.Save();
                    _app.RefreshUiLanguage();
                    break;
                }

                case "ready":
                    _ready = true;
                    Push(); // Передаём начальное состояние после загрузки UI, даже если StateChanged уже произошёл.
                    break;

                // ----- профили -----
                case "apply":
                {
                    var p = Find(S("id"));
                    if (p != null) _app.SelectProfile(p);
                    break;
                }
                case "setValue":
                {
                    var p = Find(S("id"));
                    if (p == null) break;
                    p.V[S("key")] = r.GetProperty("value").GetUInt32();
                    cfg.Save();
                    if (_app.E.Current?.Id == p.Id) _app.Reapply(p); // «на лету»
                    break;
                }
                case "resetProfile":
                {
                    var p = Find(S("id"));
                    var d = Config.Defaults().FirstOrDefault(x => x.Id == S("id"));
                    if (p != null && d != null)
                    {
                        p.V = d.V;
                        cfg.Save();
                        if (_app.E.Current?.Id == p.Id) _app.Reapply(p);
                        Toast("Значения профиля сброшены");
                    }
                    break;
                }
                case "rebuildProfiles":
                    cfg.Profiles = Config.Defaults().Concat(cfg.Profiles.Where(x => x.Custom)).ToList();
                    cfg.Save();
                    _app.Reevaluate();
                    Toast("Профили пересчитаны под этот ноутбук");
                    break;
                case "createProfile":
                {
                    var src = Find(S("base")) ?? cfg.Profiles.First();
                    int num = 1;
                    while (cfg.Profiles.Any(x => x.Id == "U" + num)) num++;
                    var nm = S("name").Trim();
                    cfg.Profiles.Add(new Profile
                    {
                        Id = "U" + num, Name = nm == "" ? "Мой профиль " + num : nm, Ac = src.Ac, EfficiencyOverlay = src.EfficiencyOverlay,
                        Custom = true, Icon = S("icon") == "" ? "sliders" : S("icon"), V = new Dictionary<string, uint>(src.V)
                    });
                    cfg.Save();
                    Toast("Профиль создан. Включайте его вручную или привяжите к игре на вкладке «Игры и программы».");
                    break;
                }
                case "deleteProfile":
                {
                    var dp = Find(S("id"));
                    if (dp != null && dp.Custom)
                    {
                        cfg.Profiles.Remove(dp);
                        foreach (var ap in cfg.Apps)
                        {
                            if (ap.ProfileAc == dp.Id) ap.ProfileAc = "AC-1";
                            if (ap.ProfileDc == dp.Id) ap.ProfileDc = "DC-2";
                        }
                        if (cfg.AcDefault == dp.Id) cfg.AcDefault = "AC-2";
                        if (cfg.DcDefault == dp.Id) cfg.DcDefault = "DC-1";
                        cfg.Save();
                        _app.Reevaluate();
                        _app.E.Discard(dp.Id);
                        Toast("Профиль удалён");
                    }
                    break;
                }

                // ----- настройки -----
                case "setCfg":
                {
                    bool v = r.GetProperty("value").GetBoolean();
                    switch (S("key"))
                    {
                        case "auto": cfg.Auto = v; break;
                        case "gameDetect": cfg.GameDetect = v; break;
                        case "boostBg": cfg.BoostBackground = v; break;
                        case "boostGame": cfg.BoostGame = v; break;
                        case "hz60": cfg.Hz60OnBattery = v; break;
                        case "lite": cfg.LiteUi = v; break;
                        case "arcNative": cfg.ArcNative = v; ArcTelemetry.Enabled = v; break;
                    }
                    cfg.Save();
                    _app.Reevaluate();
                    break;
                }
                case "setAutostart":
                    Autostart.Set(r.GetProperty("value").GetBoolean());
                    Toast(Autostart.Cached ? "ARC Power будет запускаться вместе с Windows" : "Автозапуск выключен");
                    break;
                case "setTheme":
                {
                    var th = S("value");
                    if (Themes.Has(th))
                    {
                        cfg.Theme = th;
                        Themes.Current = th;
                        cfg.Save();
                        ApplyTheme();
                        _app.RefreshOverlay();
                    }
                    break;
                }
                case "setAccent":
                {
                    var hx = S("value");
                    cfg.AccentCustom = hx;
                    Themes.SetAccent(hx);
                    cfg.Theme = "custom";
                    Themes.Current = "custom";
                    cfg.Save();
                    ApplyTheme();
                    _app.RefreshOverlay();
                    break;
                }
                case "setOv":
                {
                    switch (S("key"))
                    {
                        case "enabled": ov.Enabled = r.GetProperty("value").GetBoolean(); break;
                        case "onlyGame": ov.OnlyInGame = r.GetProperty("value").GetBoolean(); break;
                        case "corner": ov.Corner = r.GetProperty("value").GetInt32(); break;
                        case "scale": ov.Scale = r.GetProperty("value").GetInt32(); break;
                        case "opacity": ov.Opacity = r.GetProperty("value").GetInt32(); break;
                        case "bg": ov.Bg = S("value") == "gray" ? "gray" : "black"; break;
                    }
                    cfg.Save();
                    _app.RefreshOverlay();
                    break;
                }
                case "ovItem":
                {
                    var key = S("key");
                    bool on = r.GetProperty("on").GetBoolean();
                    if (on && !ov.Items.Contains(key)) ov.Items.Add(key);
                    if (!on) ov.Items.Remove(key);
                    cfg.Save();
                    _app.RefreshOverlay();
                    break;
                }
                case "ovHw":
                {
                    var key = S("key");
                    bool on = r.GetProperty("on").GetBoolean();
                    if (on && !ov.Hw.Contains(key)) ov.Hw.Add(key);
                    if (!on) ov.Hw.Remove(key);
                    cfg.Save();
                    _app.RefreshOverlay();
                    break;
                }
                case "hwList":
                {
                    var hw = HwInfo.Read();
                    Post(new
                    {
                        type = "hw", ok = hw != null,
                        items = (hw ?? new List<HwReading>()).Select(h => new { h.Key, h.Group, h.Label, h.Unit, h.Type, h.Value }).ToList()
                    });
                    break;
                }
                case "addBg":
                {
                    var nm = CleanName(S("name"));
                    if (nm != "" && !cfg.Background.Contains(nm, StringComparer.OrdinalIgnoreCase)) cfg.Background.Add(nm);
                    cfg.Save(); _app.Reevaluate();
                    break;
                }
                case "removeBg":
                    cfg.Background.RemoveAll(x => string.Equals(x, S("name"), StringComparison.OrdinalIgnoreCase));
                    cfg.Save(); _app.Reevaluate();
                    break;
                case "setTweak":
                {
                    var tw = Tweaks.All.FirstOrDefault(x => x.Id == S("id"));
                    if (tw != null) { tw.Set(r.GetProperty("value").GetBoolean()); Log.Info("tweak", tw.Id + " → " + r.GetProperty("value")); Toast("Применено"); }
                    break;
                }
                case "revertTweaks":
                    Tweaks.RevertAll();
                    Toast("Изменения Windows откачены");
                    break;
                case "killTecno":
                    foreach (var pr in Process.GetProcessesByName("TecnoPcManager"))
                    {
                        try { pr.Kill(true); } catch { }
                        pr.Dispose();
                    }
                    Log.Info("tecno", "процесс закрыт");
                    Toast("Tecno PC Manager закрыт");
                    break;
                case "arcRetry":
                    _app.Mx.ResetArc();
                    Toast("Опрос видеокарты перезапущен");
                    break;
                case "openBackup":
                    Directory.CreateDirectory(Engine.BackupDir);
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Engine.BackupDir}\"") { UseShellExecute = true });
                    break;
                case "reset":
                    _app.ResetAll(r.GetProperty("hard").GetBoolean());
                    Toast("Сброшено. Автопереключение выключено.");
                    break;

                // ----- игры и программы -----
                case "pickApp":
                {
                    using var dlg = new OpenFileDialog { Filter = "Программы (*.exe)|*.exe", Title = "Выберите игру или программу" };
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        bool isGame = !r.TryGetProperty("game", out var gv) || gv.ValueKind != JsonValueKind.False;
                        var entry = Library.FromExe(dlg.FileName, isGame);
                        if (!cfg.Apps.Any(x => string.Equals(x.Exe, entry.Exe, StringComparison.OrdinalIgnoreCase)))
                        {
                            cfg.Apps.Add(entry);
                            cfg.Save();
                            _ = EnrichAsync(entry);
                        }
                        _app.Reevaluate();
                    }
                    break;
                }
                case "scanLibraries":
                {
                    Toast("Ищу игры в Steam, Epic Games и Rockstar…");
                    _ = Task.Run(() =>
                    {
                        var found = Library.Scan();
                        BeginInvoke(new Action(() =>
                        {
                            var have = new HashSet<string>(cfg.Apps.Select(x => x.Exe), StringComparer.OrdinalIgnoreCase);
                            _scan = found.Where(x => !have.Contains(x.Exe)).ToList();
                            Post(new
                            {
                                type = "scan",
                                items = _scan.Select((x, idx) => new { key = idx, name = x.Name, exe = x.Exe, source = x.Source, steamId = x.SteamId }).ToList()
                            });
                        }));
                    });
                    break;
                }
                case "addApps":
                {
                    foreach (var el in r.GetProperty("keys").EnumerateArray())
                    {
                        int pos = el.GetInt32();
                        if (pos < 0 || pos >= _scan.Count) continue;
                        var entry = _scan[pos];
                        if (cfg.Apps.Any(x => string.Equals(x.Exe, entry.Exe, StringComparison.OrdinalIgnoreCase))) continue;
                        cfg.Apps.Add(entry);
                        _ = EnrichAsync(entry);
                    }
                    cfg.Save();
                    _app.Reevaluate();
                    break;
                }
                case "removeApp":
                {
                    var target = cfg.Apps.FirstOrDefault(x => x.Id == S("id"));
                    if (target != null)
                    {
                        try { Dxvk.Remove(target.Id); } catch (Exception ex) { Log.Error("dxvk-remove", ex); }
                        cfg.Apps.Remove(target);
                        cfg.Save();
                        _app.Reevaluate();
                    }
                    break;
                }
                case "setApp":
                {
                    var target = cfg.Apps.FirstOrDefault(x => x.Id == S("id"));
                    if (target != null)
                    {
                        switch (S("key"))
                        {
                            case "profileAc": target.ProfileAc = S("value"); break;
                            case "profileDc": target.ProfileDc = S("value"); break;
                            case "isGame": target.IsGame = r.GetProperty("value").GetBoolean(); break;
                        }
                        cfg.Save();
                        _app.Reevaluate();
                    }
                    break;
                }

                // ----- Vulkan (DXVK) -----
                case "dxvkInstall":
                {
                    var target = cfg.Apps.FirstOrDefault(x => x.Id == S("id"));
                    if (target == null) break;
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await Dxvk.Install(target, (msg, pct) => PostUi(new { type = "dxvk", id = target.Id, msg, pct, done = false }));
                            PostUi(new { type = "dxvk", id = target.Id, msg = "Готово. Запустите игру.", pct = 100, done = true }, true);
                        }
                        catch (Exception ex)
                        {
                            Log.Error("dxvk", ex);
                            PostUi(new { type = "dxvk", id = target.Id, msg = ex.Message, pct = 0, done = true, error = true }, true);
                        }
                    });
                    break;
                }
                case "dxvkRemove":
                    Dxvk.Remove(S("id"));
                    Toast("Vulkan-слой удалён, оригинальные файлы игры восстановлены");
                    break;
                case "vkProbe":
                {
                    var list = cfg.Apps.Where(x => x.IsGame && x.Path != "" && File.Exists(x.Path)).ToList();
                    _ = Task.Run(() =>
                    {
                        foreach (var item in list)
                        {
                            var pr = Dxvk.Probe(item.Path);
                            PostUi(new { type = "vkProbe", id = item.Id, api = pr.Api, x64 = pr.X64, anticheat = pr.AntiCheat, error = pr.Error });
                        }
                    });
                    break;
                }

                // ----- калибровка -----
                case "calibStart":
                {
                    var err = _app.Calib.Start();
                    if (err != null) Toast(err, "bad");
                    break;
                }
                case "calibCancel":
                    _app.Calib.Cancel();
                    break;
                case "calibApply":
                    _app.Calib.Apply();
                    Toast("Результаты применены к профилям");
                    break;
                case "calibRevert":
                    _app.Calib.Revert();
                    Toast("Прежние значения профилей возвращены");
                    break;
                case "calibGpu":
                    _app.Calib.GpuResult(r.GetProperty("score").GetDouble(), r.GetProperty("ms").GetDouble());
                    break;

                // ----- отчёты -----
                case "recStart":
                {
                    var lb = S("label");
                    _app.StartRec(lb != "" ? lb : "Сессия " + DateTime.Now.ToString("dd.MM HH:mm"));
                    Toast("Запись началась");
                    break;
                }
                case "recStop":
                    _app.StopRec();
                    Toast("Запись остановлена");
                    break;
                case "exportLogs":
                {
                    var zip = LogExport.Run(_app);
                    Reveal(zip);
                    Toast("Отчёт готов: " + Path.GetFileName(zip));
                    break;
                }
                case "copySummary":
                {
                    var txt = _app.Rec.KeySummary;
                    if (txt != "") { Clipboard.SetText(txt); Toast("Результаты скопированы"); }
                    else Toast("Сначала запишите сессию", "bad");
                    break;
                }
                case "openLogs":
                    Directory.CreateDirectory(Recorder.Dir);
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Config.Dir}\"") { UseShellExecute = true });
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("ui-cmd", ex);
            Toast(ex.Message, "bad");
        }
        Push();
    }
}
