using System.Runtime.InteropServices;
using System.Windows;
using Drawing = System.Drawing;

namespace Ekrayvo.Services;

public static class ClipboardService
{
    private const int MaxAttempts = 6;

    public static async Task CopyImageAsync(Drawing.Bitmap bitmap)
    {
        var source = BitmapSourceFactory.Create(bitmap);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                Clipboard.SetImage(source);
                return;
            }
            catch (COMException) when (attempt < MaxAttempts)
            {
                await Task.Delay(45 * attempt);
            }
        }
    }
}
