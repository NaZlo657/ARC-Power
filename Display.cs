using System.Runtime.InteropServices;

namespace ArcPower;

/// <summary>Смена частоты обновления экрана: 60 Гц на батарее, максимум от сети. Изменение временное (до выхода из сессии).</summary>
static class Display
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string? dev, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsEx(string? dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr lp);

    static DEVMODE NewDm()
    {
        var d = new DEVMODE { dmDeviceName = "", dmFormName = "" };
        d.dmSize = (ushort)Marshal.SizeOf<DEVMODE>();
        return d;
    }

    public static int CurrentHz()
    {
        var d = NewDm();
        return EnumDisplaySettings(null, -1, ref d) ? (int)d.dmDisplayFrequency : 0;
    }

    public static string Describe()
    {
        var d = NewDm();
        return EnumDisplaySettings(null, -1, ref d) ? $"{d.dmPelsWidth}×{d.dmPelsHeight} · {d.dmDisplayFrequency} Гц" : "н/д";
    }

    static bool HasMode(DEVMODE cur, int hz)
    {
        var d = NewDm();
        for (int i = 0; EnumDisplaySettings(null, i, ref d); i++)
            if (d.dmPelsWidth == cur.dmPelsWidth && d.dmPelsHeight == cur.dmPelsHeight &&
                d.dmBitsPerPel == cur.dmBitsPerPel && d.dmDisplayFrequency == (uint)hz) return true;
        return false;
    }

    static bool Set(DEVMODE cur, int hz)
    {
        cur.dmDisplayFrequency = (uint)hz;
        cur.dmFields = 0x400000 | 0x80000 | 0x100000 | 0x40000; // FREQUENCY | WIDTH | HEIGHT | BPP
        return ChangeDisplaySettingsEx(null, ref cur, IntPtr.Zero, 0, IntPtr.Zero) == 0;
    }

    public static void Apply(Config c, bool onBattery)
    {
        try
        {
            var cur = NewDm();
            if (!EnumDisplaySettings(null, -1, ref cur)) return;
            int now = (int)cur.dmDisplayFrequency;
            int target = onBattery && c.Hz60OnBattery ? 60 : c.HzHigh;
            if (target == 0 || target == now) return;
            if (target == 60 && now > 60) { c.HzHigh = now; c.Save(); }
            if (HasMode(cur, target)) Set(cur, target);
        }
        catch { }
    }

    /// <summary>Вернуть частоту, которая была до переключения на 60 Гц.</summary>
    public static void Restore(Config c) => Apply(c, false);
}
