using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Services;

public sealed record ScreenCapture(Drawing.Bitmap Bitmap, Drawing.Rectangle Bounds) : IDisposable
{
    public void Dispose() => Bitmap.Dispose();
}

public sealed class ScreenCaptureService
{
    public ScreenCapture CaptureDesktop()
    {
        var bounds = Forms.SystemInformation.VirtualScreen;
        return Capture(bounds);
    }

    public ScreenCapture CaptureMonitorAt(Drawing.Point point)
    {
        var bounds = Forms.Screen.FromPoint(point).Bounds;
        return Capture(bounds);
    }

    private static ScreenCapture Capture(Drawing.Rectangle bounds)
    {
        var bitmap = new Drawing.Bitmap(bounds.Width, bounds.Height, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, Drawing.CopyPixelOperation.SourceCopy);
        return new ScreenCapture(bitmap, bounds);
    }

    public static Drawing.Bitmap Crop(Drawing.Bitmap source, Drawing.Rectangle rectangle)
    {
        var safe = Drawing.Rectangle.Intersect(new Drawing.Rectangle(0, 0, source.Width, source.Height), rectangle);
        return source.Clone(safe, Drawing.Imaging.PixelFormat.Format32bppArgb);
    }
}
