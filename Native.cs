using System.Runtime.InteropServices;
using System.Text;

namespace ArcPower;

/// <summary>Обёртка над powrprof.dll (официальные Windows Power API) + один недокументированный Overlay API.</summary>
static class Native
{
    const string P = "powrprof.dll";

    [DllImport(P)] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr guid);
    [DllImport(P)] static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
    [DllImport(P)] static extern uint PowerDuplicateScheme(IntPtr root, ref Guid src, out IntPtr dst);
    [DllImport(P)] static extern uint PowerDeleteScheme(IntPtr root, ref Guid scheme);
    [DllImport(P)] static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport(P)] static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport(P)] static extern uint PowerWriteFriendlyName(IntPtr root, ref Guid scheme, IntPtr sub, IntPtr setting, byte[] buf, uint size);
    [DllImport(P)] static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme, IntPtr sub, IntPtr setting, IntPtr buf, ref uint size);
    [DllImport(P)] static extern uint PowerEnumerate(IntPtr root, IntPtr scheme, IntPtr sub, uint flags, uint index, IntPtr buf, ref uint size);
    [DllImport(P)] static extern uint PowerSetActiveOverlayScheme(Guid overlay);
    [DllImport(P)] static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    const uint ACCESS_SCHEME = 16;

    static void Check(uint r, string what)
    {
        if (r != 0) throw new InvalidOperationException($"{what}: код {r} (нужны права администратора?)");
    }

    public static Guid ActiveScheme()
    {
        Check(PowerGetActiveScheme(IntPtr.Zero, out var p), "PowerGetActiveScheme");
        try { return Marshal.PtrToStructure<Guid>(p); } finally { LocalFree(p); }
    }

    public static void SetActive(Guid g) => Check(PowerSetActiveScheme(IntPtr.Zero, ref g), "PowerSetActiveScheme");

    public static Guid Duplicate(Guid src)
    {
        Check(PowerDuplicateScheme(IntPtr.Zero, ref src, out var p), "PowerDuplicateScheme");
        try { return Marshal.PtrToStructure<Guid>(p); } finally { LocalFree(p); }
    }

    public static void Delete(Guid g) => PowerDeleteScheme(IntPtr.Zero, ref g);

    /// <summary>Пишет значение и в AC, и в DC индекс схемы. 0 = успех.</summary>
    public static uint Write(Guid scheme, Guid sub, Guid setting, uint value)
    {
        uint a = PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, value);
        uint d = PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref setting, value);
        return a != 0 ? a : d;
    }

    public static void SetName(Guid scheme, string name)
    {
        var bytes = Encoding.Unicode.GetBytes(name + "\0");
        PowerWriteFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, bytes, (uint)bytes.Length);
    }

    public static string? Name(Guid scheme)
    {
        uint size = 0;
        PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ref size);
        if (size == 0) return null;
        var buf = Marshal.AllocHGlobal((int)size);
        try
        {
            return PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, buf, ref size) == 0
                ? Marshal.PtrToStringUni(buf) : null;
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    public static List<Guid> Schemes()
    {
        var list = new List<Guid>();
        var buf = Marshal.AllocHGlobal(16);
        try
        {
            for (uint i = 0; ; i++)
            {
                uint size = 16;
                if (PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ACCESS_SCHEME, i, buf, ref size) != 0) break;
                list.Add(Marshal.PtrToStructure<Guid>(buf));
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
        return list;
    }

    // Windows 11 Power Mode overlay (undocumented, но используется самой Windows). Любая ошибка глушится.
    public static void SetOverlay(Guid g) { try { PowerSetActiveOverlayScheme(g); } catch { } }
    public static Guid? Overlay() { try { return PowerGetEffectiveOverlayScheme(out var g) == 0 ? g : null; } catch { return null; } }

    /// <summary>Эксклюзивный D3D-полноэкранный режим (игра).</summary>
    public static bool D3DFullscreen() => SHQueryUserNotificationState(out var s) == 0 && s == 3;
}
