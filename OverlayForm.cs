using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

namespace ArcPower;

/// <summary>Оверлей поверх игр: отдельное окно с попиксельной прозрачностью, пропускает клики, не берёт фокус.
/// Плоская тёмная подложка без градиентов, прямые углы. Ничего не внедряется в игру, поэтому безопасно для античитов.
/// Работает поверх оконного и безрамочного режимов; эксклюзивный полноэкранный режим может его скрывать.</summary>
sealed class OverlayForm : Form
{
    [StructLayout(LayoutKind.Sequential)] struct Pt { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Sz { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Op, Flags, Alpha, Format; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Pt pptDst, ref Sz psize, IntPtr hdcSrc, ref Pt pptSrc, uint crKey, ref Blend pblend, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    Point _pos;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00080000 | 0x00000020 | 0x00000080 | 0x08000000; // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    public OverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(10, 10);
    }

    static List<(string L, string V, Color C)> BuildRows(Snapshot? s, OverlayCfg o, string prof, Func<string, string> translate)
    {
        var l = new List<(string L, string V, Color C)>();
        if (s == null) return l;
        void Add(string key, string label, double? v, string fmt, string unit)
        {
            if (o.Items.Contains(key) && v.HasValue) l.Add((translate(label), v.Value.ToString(fmt, Inv) + translate(unit), Color.White));
        }
        Add("frame", "Время кадра", s.FrameMs, "0.0", " мс");
        Add("cpu", "ЦП загрузка", s.Cpu, "0", " %");
        Add("mhz", "ЦП частота", s.Mhz, "0", " МГц");
        Add("ct", "ЦП темп.", s.CT, "0", " °C");
        Add("cw", "ЦП мощность", s.CW, "0.0", " Вт");
        Add("gpu", "ГП загрузка", s.Gpu, "0", " %");
        Add("gmhz", "ГП частота", s.GMhz, "0", " МГц");
        Add("gw", "ГП мощность", s.GW, "0.0", " Вт");
        if (o.Items.Contains("glim") && s.GHasThr)
        {
            var names = ArcTelemetry.ThrottleNames(s.GThrottle);
            l.Add((translate("ГП лимит"), translate(names.Length == 0 ? "нет" : string.Join(", ", names)), names.Length == 0 ? Color.White : Color.FromArgb(245, 158, 11)));
        }
        Add("bat", "Батарея", s.BatW, "0.0", s.Charging ? " Вт ↑" : " Вт");
        if (o.Items.Contains("prof")) l.Add((translate("Профиль"), translate(prof), Color.White));
        foreach (var key in o.Hw)
        {
            var r = s.Hw.FirstOrDefault(x => x.Key == key);
            if (r != null) l.Add((r.Label.Length > 22 ? r.Label[..22] : r.Label, r.Value.ToString("0.##", Inv) + " " + r.Unit, Color.White));
        }
        return l;
    }

    static void DrawGraph(Graphics g, double[] data, float x, float y, float w, float h)
    {
        var d = data.SkipWhile(v => v <= 0).ToArray();
        if (d.Length > 60) d = d.Skip(d.Length - 60).ToArray();
        if (d.Length < 3) return;
        double mn = d.Min(), mx = d.Max();
        double rng = Math.Max(mx - mn, mx * 0.2);
        if (rng <= 0) rng = 1;
        var pts = new PointF[d.Length];
        for (int i = 0; i < d.Length; i++)
            pts[i] = new PointF(x + w * i / (d.Length - 1), y + h - 1.5f - (float)((d[i] - mn) / rng) * (h - 4));
        using var fill = new SolidBrush(Color.FromArgb(36, Themes.Accent));
        var poly = pts.Concat(new[] { new PointF(x + w, y + h), new PointF(x, y + h) }).ToArray();
        g.FillPolygon(fill, poly);
        using var pen = new Pen(Themes.Accent, 1.5f);
        g.DrawLines(pen, pts);
    }

    public void Render(Snapshot? s, OverlayCfg o, string profile, Func<string, string> translate)
    {
        if (!IsHandleCreated) return;
        float sc = Math.Clamp(o.Scale, 60, 220) / 100f;
        var rows = BuildRows(s, o, profile, translate);
        bool hero = o.Items.Contains("fps");
        float pad = 12 * sc, rowH = 19 * sc, titleH = 20 * sc;

        using var fTitle = new Font("Segoe UI Semibold", 11.5f * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        using var fHero = new Font("Segoe UI Semibold", 32 * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        using var fSm = new Font("Segoe UI", 12 * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        using var fRow = new Font("Segoe UI", 13 * sc, FontStyle.Regular, GraphicsUnit.Pixel);
        using var fRowB = new Font("Segoe UI Semibold", 13 * sc, FontStyle.Regular, GraphicsUnit.Pixel);

        using var tmp = new Bitmap(1, 1);
        using var mg = Graphics.FromImage(tmp);
        var sf = StringFormat.GenericTypographic;
        float Meas(string text, Font fnt) => mg.MeasureString(text, fnt, 10000, sf).Width;

        float lw = 0, vw = 0;
        foreach (var r in rows)
        {
            lw = Math.Max(lw, Meas(r.L, fRow));
            vw = Math.Max(vw, Meas(r.V, fRowB));
        }
        string fpsTxt = s?.Fps is double fpsVal ? fpsVal.ToString("0", Inv) : "—";
        float heroW = hero ? Meas(fpsTxt, fHero) + Meas(" FPS", fSm) + 70 * sc : 0;
        float graphH = hero && s != null && s.FpsHist.Length > 3 ? 30 * sc : 0;
        float innerW = Math.Max(Math.Max(lw + 16 * sc + vw, heroW), 170 * sc);
        float heroH = hero ? 38 * sc + (graphH > 0 ? graphH + 6 * sc : 0) : 0;
        int w = (int)Math.Ceiling(innerW + 2 * pad);
        int h = (int)Math.Ceiling(pad + titleH + heroH + rows.Count * rowH + pad);

        using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            int a = Math.Clamp(o.Opacity, 30, 100) * 255 / 100;
            Color back = o.Bg == "gray" ? Color.FromArgb(a, 32, 34, 40) : Color.FromArgb(a, 0, 0, 0);
            using (var bb = new SolidBrush(back)) g.FillRectangle(bb, 0, 0, w, h);
            using (var bp = new Pen(Color.FromArgb(70, 255, 255, 255), 1f)) g.DrawRectangle(bp, 0, 0, w - 1, h - 1);

            using var accent = new SolidBrush(Themes.Accent);
            using var muted = new SolidBrush(Color.FromArgb(225, 160, 168, 184));
            float y = pad;
            g.DrawString("ARC Power", fTitle, accent, pad, y, sf);
            g.DrawString(profile, fSm, muted, w - pad - Meas(profile, fSm), y + 1, sf);
            y += titleH;

            if (hero)
            {
                Color fc = s?.Fps is double fv
                    ? (fv >= 55 ? Color.White : fv >= 30 ? Color.FromArgb(245, 158, 11) : Color.FromArgb(239, 68, 68))
                    : Color.White;
                using (var fb = new SolidBrush(fc)) g.DrawString(fpsTxt, fHero, fb, pad, y - 4 * sc, sf);
                float fx = pad + Meas(fpsTxt, fHero) + 4 * sc;
                g.DrawString("FPS", fSm, muted, fx, y + 16 * sc, sf);
                if (s?.Low1 is double lo && lo > 0)
                {
                    string t = "1% " + lo.ToString("0", Inv);
                    g.DrawString(t, fSm, muted, w - pad - Meas(t, fSm), y + 16 * sc, sf);
                }
                y += 38 * sc;
                if (graphH > 0 && s != null)
                {
                    DrawGraph(g, s.FpsHist, pad, y, innerW, graphH);
                    y += graphH + 6 * sc;
                }
            }

            foreach (var r in rows)
            {
                g.DrawString(r.L, fRow, muted, pad, y, sf);
                using var vb = new SolidBrush(r.C);
                g.DrawString(r.V, fRowB, vb, w - pad - Meas(r.V, fRowB), y, sf);
                y += rowH;
            }
        }

        Place(w, h, sc, o.Corner);
        Push(bmp, w, h);
        SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010); // TOPMOST, NOMOVE|NOSIZE|NOACTIVATE
    }

    void Place(int w, int h, float sc, int corner)
    {
        var fg = GetForegroundWindow();
        var scr = (fg != IntPtr.Zero ? Screen.FromHandle(fg) : Screen.PrimaryScreen) ?? Screen.AllScreens[0];
        var b = scr.Bounds;
        int m = (int)(16 * sc);
        _pos = corner switch
        {
            1 => new Point(b.Right - w - m, b.Top + m),
            2 => new Point(b.Left + m, b.Bottom - h - m),
            3 => new Point(b.Right - w - m, b.Bottom - h - m),
            _ => new Point(b.Left + m, b.Top + m)
        };
        SetBounds(_pos.X, _pos.Y, w, h);
    }

    void Push(Bitmap bmp, int w, int h)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(memDc, hBmp);
            var size = new Sz { W = w, H = h };
            var src = new Pt { X = 0, Y = 0 };
            var pos = new Pt { X = _pos.X, Y = _pos.Y };
            var blend = new Blend { Op = 0, Flags = 0, Alpha = 255, Format = 1 }; // AC_SRC_OVER, AC_SRC_ALPHA
            UpdateLayeredWindow(Handle, screenDc, ref pos, ref size, memDc, ref src, 0, ref blend, 2);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screenDc);
            if (hBmp != IntPtr.Zero) { SelectObject(memDc, old); DeleteObject(hBmp); }
            DeleteDC(memDc);
        }
    }
}
