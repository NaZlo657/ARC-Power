using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ArcPower;

/// <summary>Тонкие иконки профилей, нарисованные кодом (те же, что в окне программы).</summary>
static class ProfileIcons
{
    public static string IconFor(Profile p)
    {
        if (!string.IsNullOrEmpty(p.Icon)) return p.Icon;
        return p.Id switch { "DC-1" => "battery", "DC-2" => "laptop", "AC-1" => "gamepad", "AC-2" => "chip", _ => "sliders" };
    }

    static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Bitmap Draw(string icon, Color color, int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(size / 48f, size / 48f);
        using var pen = new Pen(color, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var fill = new SolidBrush(color);

        switch (icon)
        {
            case "battery":
            {
                using (var body = Round(5, 14, 33, 20, 3.5f)) g.DrawPath(pen, body);
                using (var cap = Round(38, 21, 4.5f, 6, 1.2f)) g.DrawPath(pen, cap);
                using (var leaf = new GraphicsPath())
                {
                    leaf.AddBezier(14, 28, 14, 22.5f, 18, 19.5f, 26, 19.5f);
                    leaf.AddBezier(26, 19.5f, 26, 26, 22.5f, 30, 16.5f, 30);
                    leaf.AddBezier(16.5f, 30, 14.9f, 30, 14, 29.4f, 14, 28);
                    g.DrawPath(pen, leaf);
                }
                g.DrawLine(pen, 15.5f, 28.5f, 23, 22.5f);
                break;
            }
            case "laptop":
            {
                using (var scr = Round(9, 9, 30, 21, 2.5f)) g.DrawPath(pen, scr);
                g.DrawLine(pen, 4.5f, 36, 43.5f, 36);
                using (var bs = new GraphicsPath())
                {
                    bs.AddBezier(6, 36, 6, 38.2f, 7.3f, 39.5f, 9.5f, 39.5f);
                    bs.AddLine(9.5f, 39.5f, 38.5f, 39.5f);
                    bs.AddBezier(38.5f, 39.5f, 40.7f, 39.5f, 42, 38.2f, 42, 36);
                    g.DrawPath(pen, bs);
                }
                g.DrawPolygon(pen, new[]
                {
                    new PointF(25.5f, 12.5f), new PointF(18.5f, 20.5f), new PointF(23.5f, 20.5f),
                    new PointF(22, 27.5f), new PointF(29.5f, 18.5f), new PointF(24.5f, 18.5f)
                });
                break;
            }
            case "gamepad":
            {
                using (var pad = new GraphicsPath())
                {
                    pad.AddLine(14, 14, 34, 14);
                    pad.AddBezier(34, 14, 39, 14, 42, 18, 43, 24);
                    pad.AddLine(43, 24, 45, 34);
                    pad.AddBezier(45, 34, 45.5f, 37, 43.5f, 39, 41, 39);
                    pad.AddBezier(41, 39, 39, 39, 37.5f, 38, 36, 36);
                    pad.AddLine(36, 36, 33, 33);
                    pad.AddLine(33, 33, 15, 33);
                    pad.AddLine(15, 33, 12, 36);
                    pad.AddBezier(12, 36, 10.5f, 38, 9, 39, 7, 39);
                    pad.AddBezier(7, 39, 4.5f, 39, 2.5f, 37, 3, 34);
                    pad.AddLine(3, 34, 5, 24);
                    pad.AddBezier(5, 24, 6, 18, 9, 14, 14, 14);
                    pad.CloseFigure();
                    g.DrawPath(pen, pad);
                }
                g.DrawLine(pen, 15, 21, 15, 28);
                g.DrawLine(pen, 11.5f, 24.5f, 18.5f, 24.5f);
                g.FillEllipse(fill, 30.6f, 21.1f, 2.8f, 2.8f);
                g.FillEllipse(fill, 34.6f, 25.1f, 2.8f, 2.8f);
                break;
            }
            case "chip":
            {
                using (var chip = Round(13, 13, 22, 22, 3)) g.DrawPath(pen, chip);
                foreach (var o in new float[] { 19, 24, 29 })
                {
                    g.DrawLine(pen, o, 13, o, 7);
                    g.DrawLine(pen, o, 35, o, 41);
                    g.DrawLine(pen, 13, o, 7, o);
                    g.DrawLine(pen, 35, o, 41, o);
                }
                g.DrawPolygon(pen, new[]
                {
                    new PointF(24, 18.5f), new PointF(25.9f, 22.6f), new PointF(30, 24.5f), new PointF(25.9f, 26.4f),
                    new PointF(24, 30.5f), new PointF(22.1f, 26.4f), new PointF(18, 24.5f), new PointF(22.1f, 22.6f)
                });
                break;
            }
            default:
            {
                g.DrawLine(pen, 8, 14, 40, 14);
                g.DrawLine(pen, 8, 24, 40, 24);
                g.DrawLine(pen, 8, 34, 40, 34);
                g.DrawEllipse(pen, 13.5f, 10.5f, 7, 7);
                g.DrawEllipse(pen, 27.5f, 20.5f, 7, 7);
                g.DrawEllipse(pen, 17.5f, 30.5f, 7, 7);
                break;
            }
        }
        return bmp;
    }
}

/// <summary>Меню трея в цветах выбранной темы: плоское, с тонкой рамкой и акцентной полосой у выбранного пункта.</summary>
sealed class ArcMenuRenderer : ToolStripProfessionalRenderer
{
    public ArcMenuRenderer() { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var b = new SolidBrush(Themes.Side);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var p = new Pen(Color.FromArgb(110, Themes.Accent));
        var r = e.AffectedBounds;
        e.Graphics.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var item = e.Item;
        var g = e.Graphics;
        var rc = new Rectangle(Point.Empty, item.Size);
        if (item.Selected && item.Enabled)
        {
            using var hb = new SolidBrush(Themes.Card);
            g.FillRectangle(hb, rc);
            using var ab = new SolidBrush(Themes.Accent);
            g.FillRectangle(ab, 0, 0, 3, rc.Height);
        }
        if (item is ToolStripMenuItem mi && mi.Checked)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var cp = new Pen(Themes.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            int cx = rc.Right - 24, cy = rc.Height / 2;
            g.DrawLines(cp, new[] { new Point(cx - 5, cy), new Point(cx - 1, cy + 4), new Point(cx + 6, cy - 4) });
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Themes.Fore : Themes.Mute;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var p = new Pen(Color.FromArgb(46, Themes.Fore));
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(p, 14, y, e.Item.Width - 14, y);
    }
}
