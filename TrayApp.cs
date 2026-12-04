using Microsoft.Win32;
using System.Diagnostics;

namespace ArcPower;

sealed class TrayApp : ApplicationContext
{
    readonly Engine _e;
    readonly NotifyIcon _ni;
    readonly System.Windows.Forms.Timer _timer;
    readonly Control _ui = new();
    readonly Hotkey? _hk;
    readonly List<Image> _menuImgs = new();
    Profile? _manual;
    bool _game, _ac, _started;
    string? _appId;
    MainForm? _win;
    OverlayForm? _ov;

    public Engine E => _e;
    public Boost Bg { get; }
    public Sampler Mx { get; } = new();
    public Recorder Rec { get; } = new();
    public Calibrator Calib { get; }
    public bool Game => _game;
    public AppEntry? ActiveApp { get; private set; }
    public bool Calibrating { get; set; }
    public event Action? StateChanged;
    public event Action<Snapshot>? SnapshotReady;
    public event Action<object>? CalibMessage;

    public TrayApp(bool showWindow)
    {
        _ = _ui.Handle; // окно-приёмник для маршалинга событий в UI-поток
        var cfg = Config.Load();
        _e = new Engine(cfg);
        Bg = new Boost(cfg);
        Calib = new Calibrator(this);
        Tweaks.Init(cfg);
        ArcTelemetry.Enabled = cfg.ArcNative;
        Themes.Current = Themes.Has(cfg.Theme) ? cfg.Theme : "intel";
        Themes.SetAccent(cfg.AccentCustom);
        _ = Task.Run(Autostart.RefreshCache);

        _ni = new NotifyIcon
        {
            Icon = AppIcon.Get(), Visible = true, Text = "ARC Power",
            ContextMenuStrip = new ContextMenuStrip { Renderer = new ArcMenuRenderer(), ShowImageMargin = true, ShowCheckMargin = false }
        };
        _ni.ContextMenuStrip.Opening += (_, _) => BuildMenu();
        _ni.ContextMenuStrip.Opened += (_, _) => SysNative.RoundCorners(_ni.ContextMenuStrip!.Handle);
        _ni.DoubleClick += (_, _) => ShowWindow();

        try { _e.BackupOnce(); }
        catch (Exception ex) { MessageBox.Show(L("Не удалось сделать бэкап схем: ") + ex.Message, "ARC Power"); }

        Mx.Updated += s => { try { _ui.BeginInvoke(new Action(() => OnSnap(s))); } catch { } };
        try { _hk = new Hotkey(ToggleOverlay, 0x2 | 0x4, 0x4F); } // Ctrl+Shift+O
        catch (Exception ex) { Log.Error("hotkey", ex); }

        SystemEvents.PowerModeChanged += OnPower;                     // AC<->DC по событию Windows
        _timer = new System.Windows.Forms.Timer { Interval = 5000 };  // игры / чужая смена схемы
        _timer.Tick += (_, _) => Safe(() => Evaluate(false));
        _timer.Start();

        Log.Info("app", "запуск");
        Safe(() => Evaluate(true));
        RefreshOverlay();
        _started = true;
        if (showWindow) ShowWindow();
    }

    // ---------- публичное API ----------
    public void SelectProfile(Profile p) { _manual = p; Safe(() => Apply(p)); }
    public void Reapply(Profile p) => Safe(() => Apply(p));
    public void Reevaluate() => Safe(() => Evaluate(true));
    string L(string text)
    {
        foreach (var item in _e.Cfg.UiTranslations.OrderByDescending(x => x.Key.Length))
            if (!string.IsNullOrWhiteSpace(item.Key) && !string.IsNullOrWhiteSpace(item.Value))
                text = text.Replace(item.Key, item.Value, StringComparison.Ordinal);
        return text;
    }
    public void RefreshUiLanguage() => RefreshOverlay();
    public string TranslateUi(string text) => L(text);
    public void Notify(string text, ToolTipIcon icon = ToolTipIcon.Info) => _ni.ShowBalloonTip(3000, "ARC Power", L(text), icon);
    public void OnUi(Action a) { if (_ui.InvokeRequired) _ui.Invoke(a); else a(); }
    public void RaiseCalib(object o) { try { _ui.BeginInvoke(new Action(() => CalibMessage?.Invoke(o))); } catch { } }
    public void Changed() => StateChanged?.Invoke();

    public void ResetAll(bool hard)
    {
        Safe(() =>
        {
            _manual = null;
            Bg.Leave();
            _e.Cfg.Auto = false;
            _e.Cfg.Save();
            Display.Restore(_e.Cfg);
            if (hard) _e.HardReset(); else _e.FactoryReset();
            Log.Info("reset", hard ? "жёсткий сброс" : "сброс к заводским");
            StateChanged?.Invoke();
        });
    }

    public void StartRec(string label) { Rec.Start(label); RefreshSampling(); StateChanged?.Invoke(); }
    public string StopRec() { var s = Rec.Stop(); RefreshSampling(); StateChanged?.Invoke(); return s; }

    public void ShowWindow()
    {
        if (_win != null && !_win.IsDisposed)
        {
            if (_win.WindowState == FormWindowState.Minimized) _win.WindowState = FormWindowState.Normal;
            _win.Activate();
            return;
        }
        _win = new MainForm(this);
        _win.Show();
        RefreshSampling();
    }

    public void WindowClosed() { _win = null; Calib.Cancel(); RefreshSampling(); }

    // ---------- метрики и оверлей ----------
    bool OverlayWanted => !Calibrating && _e.Cfg.Overlay.Enabled && (!_e.Cfg.Overlay.OnlyInGame || _game);

    public void RefreshSampling() => Mx.SetActive(OverlayWanted || Rec.On || _win != null || Calibrating);

    public void RefreshOverlay()
    {
        RefreshSampling();
        UpdateOverlay(Mx.Last);
    }

    void UpdateOverlay(Snapshot? s)
    {
        if (!OverlayWanted)
        {
            if (_ov != null) { _ov.Close(); _ov = null; }
            return;
        }
        _ov ??= new OverlayForm();
        if (!_ov.Visible) _ov.Show();
        _ov.Render(s ?? Mx.Last, _e.Cfg.Overlay, _e.Current?.Id ?? "—", L);
    }

    void ToggleOverlay()
    {
        var o = _e.Cfg.Overlay;
        o.Enabled = !o.Enabled;
        _e.Cfg.Save();
        RefreshOverlay();
        StateChanged?.Invoke();
    }

    void OnSnap(Snapshot s)
    {
        try
        {
            if (Rec.On && !Calibrating) Rec.Add(s, _e.Current?.Id ?? "-", _ac, _game, (int)Math.Round(SystemInformation.PowerStatus.BatteryLifePercent * 100));
            UpdateOverlay(s);
            SnapshotReady?.Invoke(s);
        }
        catch (Exception ex) { Log.Error("snap", ex); }
    }

    // ---------- логика профилей ----------
    void OnPower(object? s, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.StatusChange && e.Mode != PowerModes.Resume) return;
        _ui.BeginInvoke(new Action(async () =>
        {
            await Task.Delay(1500); // даём Windows/DTT закончить своё переключение
            Safe(() => Evaluate(true));
        }));
    }

    void Safe(Action a)
    {
        try { a(); }
        catch (Exception ex)
        {
            Log.Error("app", ex);
            _ni.ShowBalloonTip(4000, "ARC Power", L(ex.Message), ToolTipIcon.Error);
        }
    }

    void Evaluate(bool force)
    {
        if (Calibrating) return;
        var det = _e.DetectGame();
        bool game = det.Game, ac = Engine.IsAc();
        string? appId = det.App?.Id;
        bool changed = game != _game || ac != _ac || appId != _appId;
        if (appId != _appId) Log.Info("app-detect", det.App == null ? "программа закрыта" : "запущена: " + det.App.Name);
        if (ac != _ac && _started) Log.Info("power", ac ? "питание подключено" : "питание отключено");
        if (changed) { _manual = null; force = true; }
        _game = game; _ac = ac; _appId = appId; ActiveApp = det.App;
        if (changed) RefreshOverlay();

        Bg.Update(game, det.Pids);
        if (force) Display.Apply(_e.Cfg, !ac);

        var target = _manual ?? (_e.Cfg.Auto ? _e.Decide(ac, det) : null);
        if (target != null && (force || _e.Current?.Id != target.Id || !_e.IsActive(target))) Apply(target);
        else if (force) StateChanged?.Invoke();
    }

    void Apply(Profile p)
    {
        string r;
        try { r = _e.Apply(p); } catch (Exception ex) { r = "Ошибка: " + ex.Message; }
        Log.Info("profile", p.Id + " → " + r);
        var tip = "ARC Power: " + p.Id;
        _ni.Text = tip.Length > 63 ? tip[..63] : tip;
        if (r != "OK") _ni.ShowBalloonTip(5000, "ARC Power", L(r), ToolTipIcon.Warning);
        else if (_started) _ni.ShowBalloonTip(1500, "ARC Power", L(p.Name), ToolTipIcon.None);
        StateChanged?.Invoke();
    }

    public static string OverlayName()
    {
        var o = Native.Overlay();
        if (o == null) return "н/д";
        if (o == Guid.Empty) return "Balanced";
        var s = o.Value.ToString();
        if (s.StartsWith("961cc777")) return "Best Power Efficiency";
        if (s.StartsWith("ded574b5")) return "Best Performance (!)";
        return s[..8];
    }

    // ---------- меню трея ----------
    void BuildMenu()
    {
        var m = _ni.ContextMenuStrip!;
        foreach (var im in _menuImgs) im.Dispose();
        _menuImgs.Clear();
        m.Items.Clear();
        m.BackColor = Themes.Side;
        m.ForeColor = Themes.Fore;
        m.Font = new Font("Segoe UI", 10f);
        m.MinimumSize = new Size(300, 0);

        Image MakeIcon(string name)
        {
            var b = ProfileIcons.Draw(name, Themes.Fore, 20);
            _menuImgs.Add(b);
            return b;
        }
        Image Blank()
        {
            var b = new Bitmap(20, 20);
            _menuImgs.Add(b);
            return b;
        }
        ToolStripMenuItem Make(string text, Image img, bool bold = false)
        {
            return new ToolStripMenuItem(text)
            {
                Image = img, ImageScaling = ToolStripItemImageScaling.None, Padding = new Padding(2, 9, 2, 9),
                Font = bold ? new Font(m.Font, FontStyle.Bold) : m.Font
            };
        }

        var appImg = new Bitmap(AppIcon.Get().ToBitmap(), 20, 20);
        _menuImgs.Add(appImg);
        var open = Make(L("Открыть ARC Power"), appImg, true);
        open.Click += (_, _) => ShowWindow();
        m.Items.Add(open);

        var ps = SystemInformation.PowerStatus;
        var status = Make($"{L(Engine.IsAc() ? "Сеть" : "Батарея")} {ps.BatteryLifePercent:P0} · {_e.Current?.Id ?? "—"}{(_game ? " · " + L("игра") : "")}", Blank());
        status.Enabled = false;
        m.Items.Add(status);
        m.Items.Add(new ToolStripSeparator());

        foreach (var p in _e.Cfg.Profiles)
        {
            var prof = p;
            var it = Make($"{p.Id}   {L(p.Name)}", MakeIcon(ProfileIcons.IconFor(p)));
            it.Checked = _e.Current?.Id == p.Id;
            it.Click += (_, _) => SelectProfile(prof);
            m.Items.Add(it);
        }

        m.Items.Add(new ToolStripSeparator());
        Toggle(m, Make(L("Автопереключение профилей"), Blank()), _e.Cfg.Auto, v => _e.Cfg.Auto = v);
        Toggle(m, Make(L("Автопрофили для игр и программ"), Blank()), _e.Cfg.GameDetect, v => _e.Cfg.GameDetect = v);
        Toggle(m, Make(L("Оверлей") + "   Ctrl+Shift+O", Blank()), _e.Cfg.Overlay.Enabled, v => _e.Cfg.Overlay.Enabled = v);
        m.Items.Add(new ToolStripSeparator());
        var exit = Make(L("Выход"), Blank());
        exit.Click += (_, _) => ExitThread();
        m.Items.Add(exit);
    }

    void Toggle(ContextMenuStrip m, ToolStripMenuItem it, bool value, Action<bool> set)
    {
        it.CheckOnClick = true;
        it.Checked = value;
        it.CheckedChanged += (_, _) => { set(it.Checked); _e.Cfg.Save(); Reevaluate(); RefreshOverlay(); StateChanged?.Invoke(); };
        m.Items.Add(it);
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.PowerModeChanged -= OnPower;
        _timer.Stop();
        try { Calib.Cancel(); } catch { }
        try { if (Rec.On) Rec.Stop(); } catch { }
        try { _hk?.Dispose(); } catch { }
        try { _ov?.Close(); } catch { }
        try { Mx.Dispose(); } catch { }
        try { Bg.Leave(); Display.Restore(_e.Cfg); } catch { }
        ArcTelemetry.ClearGuard();
        Log.Info("app", "выход");
        _ni.Visible = false;
        _ni.Dispose();
        base.ExitThreadCore();
    }
}
