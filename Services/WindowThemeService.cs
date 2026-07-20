using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Ekrayvo.Services;

public static class WindowThemeService
{
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    public static void UseDarkTitleBar(Window window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10)) return;

        if (new WindowInteropHelper(window).Handle != IntPtr.Zero)
        {
            Apply(window);
            return;
        }

        EventHandler? handler = null;
        handler = (_, _) =>
        {
            window.SourceInitialized -= handler;
            Apply(window);
        };
        window.SourceInitialized += handler;
    }

    private static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;

        var enabled = 1;
        if (DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkModeBefore20H1, ref enabled, sizeof(int));

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;

        var captionColor = ToColorRef(23, 24, 29);
        var borderColor = ToColorRef(42, 43, 49);
        var textColor = ToColorRef(247, 248, 250);
        DwmSetWindowAttribute(handle, DwmwaCaptionColor, ref captionColor, sizeof(int));
        DwmSetWindowAttribute(handle, DwmwaBorderColor, ref borderColor, sizeof(int));
        DwmSetWindowAttribute(handle, DwmwaTextColor, ref textColor, sizeof(int));
    }

    private static int ToColorRef(byte red, byte green, byte blue) => red | green << 8 | blue << 16;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr windowHandle, int attribute, ref int value, int valueSize);

}
