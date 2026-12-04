using System.Runtime.InteropServices;

namespace ArcPower;

/// <summary>Глобальная горячая клавиша (по умолчанию Ctrl+Shift+O — вкл/выкл оверлей).</summary>
sealed class Hotkey : NativeWindow, IDisposable
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

    readonly Action _cb;
    public bool Ok { get; }

    public Hotkey(Action cb, uint mod, uint vk)
    {
        _cb = cb;
        CreateHandle(new CreateParams());
        Ok = RegisterHotKey(Handle, 1, mod | 0x4000, vk); // MOD_NOREPEAT
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312) _cb(); // WM_HOTKEY
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        try { UnregisterHotKey(Handle, 1); DestroyHandle(); } catch { }
    }
}
