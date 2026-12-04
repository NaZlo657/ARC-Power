using System.Runtime.InteropServices;

namespace ArcPower;

static class SysNative
{
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_POWER_THROTTLING_STATE { public uint Version; public uint ControlMask; public uint StateMask; }

    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetProcessInformation(IntPtr h, int cls, ref PROCESS_POWER_THROTTLING_STATE info, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>EcoQoS процесса (то же, что «Режим эффективности» в диспетчере задач).
    /// mode: 1 = включить (E-ядра, низкая частота), 0 = явно запретить, -1 = вернуть решение системе.</summary>
    public static bool SetEco(int pid, int mode)
    {
        var h = OpenProcess(0x0200 | 0x1000, false, pid); // SET_INFORMATION | QUERY_LIMITED_INFORMATION
        if (h == IntPtr.Zero) return false;
        try
        {
            var s = new PROCESS_POWER_THROTTLING_STATE
            {
                Version = 1,
                ControlMask = mode < 0 ? 0u : 1u,
                StateMask = mode == 1 ? 1u : 0u
            };
            return SetProcessInformation(h, 4, ref s, Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
        }
        finally { CloseHandle(h); }
    }

    public static void DarkTitleBar(IntPtr hwnd, Color caption, bool dark = true)
    {
        int v = dark ? 1 : 0;
        try { DwmSetWindowAttribute(hwnd, 20, ref v, 4); } catch { }
        int cap = caption.R | (caption.G << 8) | (caption.B << 16); // COLORREF 0x00BBGGRR
        int txt = dark ? 0x00FFFFFF : 0x003F2012;
        try { DwmSetWindowAttribute(hwnd, 35, ref cap, 4); DwmSetWindowAttribute(hwnd, 34, ref cap, 4); DwmSetWindowAttribute(hwnd, 36, ref txt, 4); } catch { }
    }

    public static void RoundCorners(IntPtr hwnd)
    {
        int v = 2; // DWMWCP_ROUND
        try { DwmSetWindowAttribute(hwnd, 33, ref v, 4); } catch { }
    }
}
