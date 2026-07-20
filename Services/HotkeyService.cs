using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Ekrayvo.Services;

public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0xA11;
    private readonly IntPtr _handle;
    private readonly HwndSource _source;
    private bool _registered;
    public event Action? Pressed;

    public HotkeyService(Window window)
    {
        _handle = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(_handle);
        _source.AddHook(WndProc);
    }

    public bool Register(string gesture)
    {
        Unregister();
        if (!TryParse(gesture, out var modifiers, out var key)) return false;
        _registered = RegisterHotKey(_handle, HotkeyId, modifiers | 0x4000u, (uint)KeyInterop.VirtualKeyFromKey(key));
        return _registered;
    }

    public void Unregister()
    {
        if (_registered) UnregisterHotKey(_handle, HotkeyId);
        _registered = false;
    }

    public static bool TryParse(string text, out uint modifiers, out Key key)
    {
        modifiers = 0;
        key = Key.None;
        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var raw in parts)
        {
            var part = raw.ToUpperInvariant();
            if (part is "ALT") modifiers |= 0x0001;
            else if (part is "CTRL" or "CONTROL") modifiers |= 0x0002;
            else if (part is "SHIFT") modifiers |= 0x0004;
            else if (part is "WIN" or "WINDOWS") modifiers |= 0x0008;
            else if (Enum.TryParse<Key>(raw, true, out var parsed)) key = parsed;
        }
        return modifiers != 0 && key != Key.None;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312 && wParam.ToInt32() == HotkeyId)
        {
            Pressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
        _source.RemoveHook(WndProc);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
