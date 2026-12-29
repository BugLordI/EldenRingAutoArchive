using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace AutoArchiveNext;

internal sealed class WindowKeys : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint NoRepeat = 0x4000;
    private const uint ControlShift = 0x0002 | 0x0004;
    private readonly HwndSource source;
    private readonly Action backup;
    private int registered;

    public WindowKeys(IntPtr hwnd, Action onBackup)
    {
        source = HwndSource.FromHwnd(hwnd);
        backup = onBackup;
        source.AddHook(Receive);
    }

    public string Register(string shortcut)
    {
        var (modifiers, key) = shortcut switch
        {
            "F8" => (0u, 0x77u),
            "F9" => (0u, 0x78u),
            "F12" => (0u, 0x7Bu),
            "Ctrl+Shift+1" => (ControlShift, 0x31u),
            "Ctrl+Shift+2" => (ControlShift, 0x32u),
            _ => throw new ArgumentException("请选择可用的快捷键。")
        };
        // 先以新按键的虚拟键码注册，失败时原快捷键仍能使用。
        int id = (int)key;
        if (registered == id) return "";
        if (!RegisterHotKey(source.Handle, id, modifiers | NoRepeat, key))
            return $"{shortcut} 无法注册，请在设置中更换快捷键。";
        if (registered != 0) UnregisterHotKey(source.Handle, registered);
        registered = id;
        return "";
    }

    private IntPtr Receive(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam == registered && registered != 0)
        {
            handled = true;
            backup();
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (registered != 0) UnregisterHotKey(source.Handle, registered);
        source.RemoveHook(Receive);
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
