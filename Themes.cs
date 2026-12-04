namespace ArcPower;

/// <summary>Цветовые схемы (должны совпадать с CSS в ui/style.css). Используются для заголовка окна, меню трея и оверлея.</summary>
static class Themes
{
    public static string Current = "intel";
    public static Color CustomAccent = Color.FromArgb(0, 168, 255);
    public static bool IsLight => Current == "light";

    static Color C(int r, int g, int b) => Color.FromArgb(r, g, b);

    static readonly Dictionary<string, (Color Side, Color Bg, Color Card, Color Accent)> Map = new()
    {
        ["intel"]    = (C(6, 13, 40),   C(19, 33, 74),  C(30, 46, 99),   C(0, 168, 255)),
        ["graphite"] = (C(14, 16, 19),  C(26, 29, 34),  C(38, 42, 49),   C(56, 189, 248)),
        ["violet"]   = (C(12, 7, 32),   C(26, 16, 56),  C(43, 27, 90),   C(168, 85, 247)),
        ["emerald"]  = (C(4, 18, 15),   C(12, 36, 32),  C(21, 56, 47),   C(16, 185, 129)),
        ["ember"]    = (C(18, 8, 5),    C(38, 19, 13),  C(58, 32, 22),   C(255, 122, 26)),
        ["ocean"]    = (C(4, 20, 26),   C(10, 37, 48),  C(18, 54, 70),   C(34, 211, 238)),
        ["crimson"]  = (C(19, 5, 9),    C(42, 15, 22),  C(64, 23, 31),   C(244, 63, 94)),
        ["rose"]     = (C(22, 8, 18),   C(46, 18, 38),  C(70, 25, 58),   C(244, 114, 182)),
        ["midnight"] = (C(0, 0, 0),     C(7, 8, 12),    C(18, 20, 27),   C(129, 140, 248)),
        ["forest"]   = (C(8, 17, 10),   C(20, 36, 20),  C(31, 54, 31),   C(132, 204, 22)),
        ["light"]    = (C(255, 255, 255), C(241, 244, 250), C(255, 255, 255), C(10, 132, 255)),
    };

    public static void SetAccent(string hex)
    {
        try
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 6)
                CustomAccent = Color.FromArgb(Convert.ToInt32(hex[..2], 16), Convert.ToInt32(hex[2..4], 16), Convert.ToInt32(hex[4..6], 16));
        }
        catch { }
    }

    public static bool Has(string id) => id == "custom" || Map.ContainsKey(id);

    static (Color Side, Color Bg, Color Card, Color Accent) G
    {
        get
        {
            if (Current == "custom") return (C(14, 16, 19), C(26, 29, 34), C(38, 42, 49), CustomAccent);
            return Map.TryGetValue(Current, out var v) ? v : Map["intel"];
        }
    }

    public static Color Side => G.Side;
    public static Color Bg => G.Bg;
    public static Color Card => G.Card;
    public static Color Accent => G.Accent;
    public static Color Fore => IsLight ? C(18, 32, 63) : Color.White;
    public static Color Mute => IsLight ? C(91, 107, 140) : C(157, 176, 220);
}
