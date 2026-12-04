using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ArcPower;

/// <summary>Значок ARC Power: тёмный квадрат и открытая дуга-«спидометр» с иглой.</summary>
static class AppIcon
{
    static Icon? _icon;

    public static Icon Get()
    {
        if (_icon != null) return _icon;
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            float x = 1.5f, y = 1.5f, w = 29, d = 8;
            using var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + w - d, d, d, 0, 90);
            path.AddArc(x, y + w - d, d, d, 90, 90);
            path.CloseFigure();
            using var fill = new SolidBrush(Color.FromArgb(255, 6, 13, 40));
            g.FillPath(fill, path);
            using var arc = new Pen(Color.FromArgb(255, 0, 168, 255), 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(arc, 7f, 7f, 18f, 18f, 135, 270);
            using var needle = new Pen(Color.White, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(needle, 16, 16, 21.5f, 10.5f);
        }
        _icon = Icon.FromHandle(bmp.GetHicon());
        return _icon;
    }
}
