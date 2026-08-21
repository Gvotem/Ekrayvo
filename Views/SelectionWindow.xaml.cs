using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Ekrayvo.Services;
using Drawing = System.Drawing;

namespace Ekrayvo.Views;

public enum SelectionPurpose
{
    ImageSearch,
    TextRecognition,
    Screenshot
}

public partial class SelectionWindow : Window
{
    private readonly ScreenCapture _capture;
    private System.Windows.Point _start;
    private bool _dragging;
    public Drawing.Bitmap? Selection { get; private set; }

    public SelectionWindow(
        ScreenCapture capture,
        SelectionPurpose purpose = SelectionPurpose.ImageSearch,
        bool preventActivation = false)
    {
        InitializeComponent();
        _capture = capture;
        WindowActivationService.SetPreventActivation(this, preventActivation);
        if (purpose == SelectionPurpose.TextRecognition)
        {
            HintTitle.Text = "Выберите область с текстом";
            HintDescription.Text = "Обведите нужный текст · ESC — отмена";
            SelectionRect.Stroke = new SolidColorBrush(Color.FromRgb(71, 207, 255));
            SelectionRect.Fill = new SolidColorBrush(Color.FromArgb(18, 71, 207, 255));
            SelectionRect.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(27, 200, 255),
                BlurRadius = 22,
                ShadowDepth = 0,
                Opacity = 0.9
            };
        }
        else if (purpose == SelectionPurpose.Screenshot)
        {
            HintTitle.Text = "Снимок области";
            HintDescription.Text = "Обведите нужную область · ESC — отмена";
            SelectionRect.Stroke = new SolidColorBrush(Color.FromRgb(78, 224, 170));
            SelectionRect.Fill = new SolidColorBrush(Color.FromArgb(18, 78, 224, 170));
            SelectionRect.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(78, 224, 170),
                BlurRadius = 22,
                ShadowDepth = 0,
                Opacity = 0.9
            };
        }
        ScreenshotImage.Source = BitmapSourceFactory.Create(capture.Bitmap);
        Left = capture.Bounds.Left;
        Top = capture.Bounds.Top;
        Width = capture.Bounds.Width;
        Height = capture.Bounds.Height;
        Loaded += (_, _) =>
        {
            if (!preventActivation) Activate();
            Root.Opacity = 0;
            Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190)));
        };
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _start = e.GetPosition(Root);
        _dragging = true;
        Hint.Visibility = Visibility.Collapsed;
        SelectionRect.Visibility = Visibility.Visible;
        CaptureMouse();
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_dragging) return;
        DrawSelection(e.GetPosition(Root));
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        ReleaseMouseCapture();
        var end = e.GetPosition(Root);
        var left = Math.Min(_start.X, end.X);
        var top = Math.Min(_start.Y, end.Y);
        var width = Math.Abs(end.X - _start.X);
        var height = Math.Abs(end.Y - _start.Y);
        if (width < 8 || height < 8) { SelectionRect.Visibility = Visibility.Collapsed; return; }

        var sx = _capture.Bitmap.Width / ActualWidth;
        var sy = _capture.Bitmap.Height / ActualHeight;
        var pixelRect = new Drawing.Rectangle((int)(left * sx), (int)(top * sy), Math.Max(1, (int)(width * sx)), Math.Max(1, (int)(height * sy)));
        Selection = ScreenCaptureService.Crop(_capture.Bitmap, pixelRect);
        DialogResult = true;
    }

    private void DrawSelection(System.Windows.Point end)
    {
        var left = Math.Min(_start.X, end.X);
        var top = Math.Min(_start.Y, end.Y);
        System.Windows.Controls.Canvas.SetLeft(SelectionRect, left);
        System.Windows.Controls.Canvas.SetTop(SelectionRect, top);
        SelectionRect.Width = Math.Abs(end.X - _start.X);
        SelectionRect.Height = Math.Abs(end.Y - _start.Y);
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) DialogResult = false;
    }
}
