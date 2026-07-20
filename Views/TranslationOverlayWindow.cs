using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Ekrayvo.Models;
using Ekrayvo.Services;
using Drawing = System.Drawing;

namespace Ekrayvo.Views;

public sealed class TranslationOverlayWindow : Window
{
    private bool _closing;

    public TranslationOverlayWindow(
        ScreenCapture capture,
        IReadOnlyList<OcrTextBlock> blocks,
        IReadOnlyList<string> translations,
        bool preventActivation = true)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Black;
        ShowInTaskbar = false;
        ShowActivated = !preventActivation;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Left = capture.Bounds.Left;
        Top = capture.Bounds.Top;
        Width = capture.Bounds.Width;
        Height = capture.Bounds.Height;
        Opacity = 0;
        WindowActivationService.SetPreventActivation(this, preventActivation);

        var screenshot = BitmapSourceFactory.Create(capture.Bitmap);
        var canvas = new Canvas
        {
            Width = Width,
            Height = Height,
            ClipToBounds = true,
            Background = new ImageBrush(screenshot) { Stretch = Stretch.Fill }
        };
        Content = canvas;

        var scaleX = Width / capture.Bitmap.Width;
        var scaleY = Height / capture.Bitmap.Height;

        for (var i = 0; i < blocks.Count && i < translations.Count; i++)
        {
            AddTranslationBlock(canvas, screenshot, capture.Bitmap, blocks[i], translations[i], scaleX, scaleY);
        }

        var hint = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(235, 32, 32, 32)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 9, 14, 9),
            Child = new TextBlock
            {
                Text = "Перевод · ESC или щелчок — закрыть",
                Foreground = Brushes.White,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 12
            },
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.4 }
        };
        Canvas.SetTop(hint, 24);
        Canvas.SetRight(hint, 24);
        canvas.Children.Add(hint);

        canvas.Children.Add(CreateEdgeGlow(Width, Height));

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) CloseAnimated();
        };
        MouseLeftButtonDown += (_, _) => CloseAnimated();
        Loaded += (_, _) =>
        {
            if (!preventActivation) Activate();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        };
    }

    private static void AddTranslationBlock(
        Canvas canvas,
        BitmapSource screenshot,
        Drawing.Bitmap bitmap,
        OcrTextBlock source,
        string translation,
        double scaleX,
        double scaleY)
    {
        translation = translation.Trim();
        if (translation.Length == 0 || string.Equals(source.Text.Trim(), translation, StringComparison.OrdinalIgnoreCase)) return;

        var originalLeft = source.Bounds.Left * scaleX;
        var originalTop = source.Bounds.Top * scaleY;
        var originalWidth = Math.Max(20, source.Bounds.Width * scaleX);
        var originalHeight = Math.Max(14, source.Bounds.Height * scaleY);

        var lengthRatio = Math.Max(1, (double)translation.Length / Math.Max(1, source.Text.Length));
        var widthFactor = Math.Clamp(Math.Sqrt(lengthRatio) * 1.08, 1.08, 1.85);
        var maximumWidth = Math.Min(620, Math.Max(originalWidth, canvas.Width - 16));
        var blockWidth = Math.Min(maximumWidth, Math.Max(originalWidth + 10, originalWidth * widthFactor));
        var left = Math.Clamp(originalLeft - (blockWidth - originalWidth) / 2, 6, Math.Max(6, canvas.Width - blockWidth - 6));
        blockWidth = Math.Min(blockWidth, canvas.Width - left - 6);

        var contentWidth = Math.Max(18, blockWidth - 10);
        var preferredSize = Math.Clamp(originalHeight * 0.72, 10.5, 44);
        var maximumTextHeight = Math.Max(originalHeight + 4, originalHeight * 1.45);
        var text = CreateFittedText(translation, contentWidth, maximumTextHeight, preferredSize);
        var blockHeight = Math.Max(originalHeight + 4, Math.Min(maximumTextHeight + 8, text.DesiredSize.Height + 7));
        var top = Math.Clamp(originalTop - (blockHeight - originalHeight) / 2, 4, Math.Max(4, canvas.Height - blockHeight - 4));

        var sampled = SampleSurroundingColor(bitmap, source.Bounds);
        var luminance = (sampled.R * 299 + sampled.G * 587 + sampled.B * 114) / 1000;
        var foreground = luminance > 150 ? Color.FromRgb(28, 28, 28) : Color.FromRgb(248, 249, 251);
        text.Foreground = new SolidColorBrush(foreground);

        var viewbox = new Rect(
            Math.Max(0, left / scaleX),
            Math.Max(0, top / scaleY),
            Math.Min(bitmap.Width - left / scaleX, blockWidth / scaleX),
            Math.Min(bitmap.Height - top / scaleY, blockHeight / scaleY));
        var patchBrush = new ImageBrush(screenshot)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = viewbox,
            Stretch = Stretch.Fill
        };

        var patch = new Rectangle
        {
            Width = blockWidth,
            Height = blockHeight,
            Fill = patchBrush,
            Effect = new BlurEffect { Radius = Math.Clamp(originalHeight * 0.42, 7, 16), KernelType = KernelType.Gaussian },
            IsHitTestVisible = false
        };

        const byte tintOpacity = 238;
        var tint = new Border
        {
            Width = blockWidth,
            Height = blockHeight,
            Background = new SolidColorBrush(Color.FromArgb((byte)tintOpacity, sampled.R, sampled.G, sampled.B)),
            CornerRadius = new CornerRadius(Math.Clamp(originalHeight * 0.12, 2, 5)),
            IsHitTestVisible = false
        };

        var content = new Grid
        {
            Width = blockWidth,
            Height = blockHeight,
            ClipToBounds = true,
            IsHitTestVisible = false
        };
        content.Children.Add(patch);
        content.Children.Add(tint);
        content.Children.Add(new Border
        {
            Padding = new Thickness(5, 2, 5, 2),
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = text
        });

        Canvas.SetLeft(content, left);
        Canvas.SetTop(content, top);
        canvas.Children.Add(content);
    }

    private static TextBlock CreateFittedText(string value, double width, double maximumHeight, double preferredSize)
    {
        var text = new TextBlock
        {
            Text = value,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontWeight = FontWeights.Medium,
            TextWrapping = TextWrapping.NoWrap,
            TextAlignment = TextAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };

        for (var size = preferredSize; size >= 9; size -= 0.5)
        {
            text.FontSize = size;
            text.LineHeight = Math.Max(10.5, size * 1.12);
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (text.DesiredSize.Width <= width && text.DesiredSize.Height <= maximumHeight) break;
        }

        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        if (text.DesiredSize.Width > width)
        {
            text.TextWrapping = TextWrapping.Wrap;
            text.Measure(new Size(width, double.PositiveInfinity));
        }
        return text;
    }

    private static Drawing.Color SampleSurroundingColor(Drawing.Bitmap bitmap, Rect bounds)
    {
        var left = Math.Clamp((int)Math.Floor(bounds.Left), 0, bitmap.Width - 1);
        var top = Math.Clamp((int)Math.Floor(bounds.Top), 0, bitmap.Height - 1);
        var right = Math.Clamp((int)Math.Ceiling(bounds.Right), left, bitmap.Width - 1);
        var bottom = Math.Clamp((int)Math.Ceiling(bounds.Bottom), top, bitmap.Height - 1);
        var offset = Math.Max(2, Math.Min(7, (bottom - top) / 4));
        var horizontalStep = Math.Max(1, (right - left) / 24);
        var verticalStep = Math.Max(1, (bottom - top) / 10);
        var colors = new List<Drawing.Color>();

        for (var x = left; x <= right; x += horizontalStep)
        {
            colors.Add(bitmap.GetPixel(x, Math.Max(0, top - offset)));
            colors.Add(bitmap.GetPixel(x, Math.Min(bitmap.Height - 1, bottom + offset)));
        }
        for (var y = top; y <= bottom; y += verticalStep)
        {
            colors.Add(bitmap.GetPixel(Math.Max(0, left - offset), y));
            colors.Add(bitmap.GetPixel(Math.Min(bitmap.Width - 1, right + offset), y));
        }

        if (colors.Count == 0) return bitmap.GetPixel(left, top);
        var red = colors.Select(color => color.R).OrderBy(value => value).ElementAt(colors.Count / 2);
        var green = colors.Select(color => color.G).OrderBy(value => value).ElementAt(colors.Count / 2);
        var blue = colors.Select(color => color.B).OrderBy(value => value).ElementAt(colors.Count / 2);
        return Drawing.Color.FromArgb(red, green, blue);
    }

    private void CloseAnimated()
    {
        if (_closing) return;
        _closing = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(140));
        animation.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, animation);
    }

    private static Grid CreateEdgeGlow(double width, double height)
    {
        var glow = new Grid { Width = width, Height = height, IsHitTestVisible = false };
        glow.Children.Add(CreateGlowEdge(horizontal: true, fromStart: true));
        glow.Children.Add(CreateGlowEdge(horizontal: true, fromStart: false));
        glow.Children.Add(CreateGlowEdge(horizontal: false, fromStart: true));
        glow.Children.Add(CreateGlowEdge(horizontal: false, fromStart: false));
        return glow;
    }

    private static Rectangle CreateGlowEdge(bool horizontal, bool fromStart)
    {
        var edge = new Rectangle();
        if (horizontal)
        {
            edge.Height = 42;
            edge.VerticalAlignment = fromStart ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        }
        else
        {
            edge.Width = 42;
            edge.HorizontalAlignment = fromStart ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        }

        var start = horizontal
            ? (fromStart ? new Point(0, 0) : new Point(0, 1))
            : (fromStart ? new Point(0, 0) : new Point(1, 0));
        var end = horizontal
            ? (fromStart ? new Point(0, 1) : new Point(0, 0))
            : (fromStart ? new Point(1, 0) : new Point(0, 0));
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(105, 255, 120, 30), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(54, 255, 138, 42), 0.18));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(18, 255, 157, 67), 0.52));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 157, 67), 1));
        edge.Fill = brush;
        return edge;
    }
}
