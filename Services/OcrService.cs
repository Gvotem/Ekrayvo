using System.Text.RegularExpressions;
using Ekrayvo.Models;
using OpenCvSharp;
using Sdcb.PaddleInference;
using Sdcb.PaddleOCR;
using Sdcb.PaddleOCR.Models.Local;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using Drawing = System.Drawing;

namespace Ekrayvo.Services;

public sealed class OcrService : IDisposable
{
    private readonly Lazy<PaddleOcrAll> _paddle = new(CreatePaddleEngine, LazyThreadSafetyMode.ExecutionAndPublication);
    private bool _disposed;

    public string LastEngine { get; private set; } = "None";
    public string? LastPaddleError { get; private set; }

    public async Task<IReadOnlyList<OcrTextBlock>> RecognizeAsync(Drawing.Bitmap bitmap)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            var paddleBlocks = await Task.Run(() => RecognizeWithPaddle(bitmap));
            if (paddleBlocks.Count > 0)
            {
                LastEngine = "PaddleOCR";
                return paddleBlocks;
            }
        }
        catch (Exception exception)
        {
            LastPaddleError = exception.ToString();
            // Windows OCR remains available if the native Paddle runtime cannot start.
        }

        var windowsBlocks = await RecognizeWithWindowsAsync(bitmap);
        LastEngine = "Windows OCR";
        return windowsBlocks;
    }

    private IReadOnlyList<OcrTextBlock> RecognizeWithPaddle(Drawing.Bitmap bitmap)
    {
        using var memory = new MemoryStream();
        bitmap.Save(memory, Drawing.Imaging.ImageFormat.Png);
        using var source = Cv2.ImDecode(memory.ToArray(), ImreadModes.Color);
        if (source.Empty()) return Array.Empty<OcrTextBlock>();

        var result = _paddle.Value.Run(source);
        var blocks = new List<OcrTextBlock>(result.Regions.Length);

        foreach (var region in result.Regions)
        {
            var text = NormalizeText(region.Text);
            if (text.Length == 0 || region.Score < 0.42f) continue;

            var points = region.Rect.Points();
            var left = Math.Clamp(points.Min(point => point.X), 0, bitmap.Width - 1);
            var top = Math.Clamp(points.Min(point => point.Y), 0, bitmap.Height - 1);
            var right = Math.Clamp(points.Max(point => point.X), left + 1, bitmap.Width);
            var bottom = Math.Clamp(points.Max(point => point.Y), top + 1, bitmap.Height);
            if (right - left < 3 || bottom - top < 3) continue;

            blocks.Add(new OcrTextBlock(text, new System.Windows.Rect(left, top, right - left, bottom - top)));
        }

        return blocks
            .OrderBy(block => Math.Round(block.Bounds.Top / Math.Max(12, block.Bounds.Height)))
            .ThenBy(block => block.Bounds.Left)
            .ToArray();
    }

    private static PaddleOcrAll CreatePaddleEngine()
    {
        var engine = new PaddleOcrAll(LocalFullModels.CyrillicV5, PaddleDevice.Mkldnn())
        {
            AllowRotateDetection = false,
            Enable180Classification = false
        };

        engine.Detector.MaxSize = 2560;
        engine.Detector.MinSize = 3;
        engine.Detector.BoxThreshold = 0.28f;
        engine.Detector.BoxScoreThreahold = 0.45f;
        engine.Detector.UnclipRatio = 1.55f;
        return engine;
    }

    private static async Task<IReadOnlyList<OcrTextBlock>> RecognizeWithWindowsAsync(Drawing.Bitmap bitmap)
    {
        using var memory = new MemoryStream();
        bitmap.Save(memory, Drawing.Imaging.ImageFormat.Png);
        using var randomStream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(randomStream))
        {
            writer.WriteBytes(memory.ToArray());
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }
        randomStream.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(randomStream);
        using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                     ?? throw new InvalidOperationException("В Windows не установлен язык для распознавания текста.");
        var result = await engine.RecognizeAsync(softwareBitmap);

        return result.Lines
            .Where(line => !string.IsNullOrWhiteSpace(line.Text) && line.Words.Count > 0)
            .Select(line =>
            {
                var left = line.Words.Min(word => word.BoundingRect.X);
                var top = line.Words.Min(word => word.BoundingRect.Y);
                var right = line.Words.Max(word => word.BoundingRect.X + word.BoundingRect.Width);
                var bottom = line.Words.Max(word => word.BoundingRect.Y + word.BoundingRect.Height);
                return new OcrTextBlock(NormalizeText(line.Text), new System.Windows.Rect(left, top, right - left, bottom - top));
            })
            .Where(block => block.Text.Length > 0)
            .ToArray();
    }

    private static string NormalizeText(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_paddle.IsValueCreated) _paddle.Value.Dispose();
    }
}
