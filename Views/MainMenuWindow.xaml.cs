using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Ekrayvo.Models;
using Ekrayvo.Services;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Views;

public partial class MainMenuWindow : Window
{
    private readonly SettingsService _settings;
    private readonly ScreenCaptureService _capture = new();
    private readonly OcrService _ocr = new();
    private readonly TranslationService _translation = new();
    private readonly LensSearchService _lens = new();
    private readonly DispatcherTimer _outsideClickTimer;
    private bool _working;
    private bool _dragging;
    private bool _mouseWasPressed;
    private bool _invokedFromFullscreen;
    private System.Drawing.Point _invocationPoint;
    private ScreenCapture? _invocationCapture;
    public event Action? SettingsRequested;

    public MainMenuWindow(SettingsService settings)
    {
        InitializeComponent();
        _settings = settings;
        _outsideClickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        _outsideClickTimer.Tick += OutsideClickTimer_Tick;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) HideAnimated(); };
    }

    protected override void OnClosed(EventArgs e)
    {
        _outsideClickTimer.Stop();
        DisposeInvocationCapture();
        _ocr.Dispose();
        base.OnClosed(e);
    }

    public void ShowAtCursor()
    {
        var point = Forms.Cursor.Position;
        _invocationPoint = point;
        _invokedFromFullscreen = WindowActivationService.IsForegroundWindowFullscreen();
        WindowActivationService.SetPreventActivation(this, _invokedFromFullscreen);
        DisposeInvocationCapture();
        try
        {
            _invocationCapture = _capture.CaptureMonitorAt(point);
        }
        catch
        {
            // A fresh capture will be attempted after action selection if this one fails.
        }
        var invocationScreen = Forms.Screen.FromPoint(point);
        var area = invocationScreen.WorkingArea;
        if (_settings.Current.MenuLeft is double savedLeft && _settings.Current.MenuTop is double savedTop && IsPositionOnScreen(savedLeft, savedTop, invocationScreen))
        {
            Left = savedLeft;
            Top = savedTop;
        }
        else
        {
            Left = Math.Clamp(point.X - Width / 2, area.Left + 8, area.Right - Width - 8);
            Top = Math.Clamp(point.Y - 40, area.Top + 8, area.Bottom - Height - 8);
        }
        StatusText.Text = _settings.Current.Hotkey.ToUpperInvariant();
        Opacity = 0;
        MenuScale.ScaleX = MenuScale.ScaleY = 0.95;
        Show();
        if (!_invokedFromFullscreen)
        {
            WindowActivationService.ForceActivate(this);
            Dispatcher.BeginInvoke(
                DispatcherPriority.Input,
                new Action(() => WindowActivationService.ForceActivate(this)));
        }
        _mouseWasPressed = Forms.Control.MouseButtons != Forms.MouseButtons.None;
        _outsideClickTimer.Start();
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
        MenuScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, new DoubleAnimation(0.95, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        MenuScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(0.95, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public void HideAnimated()
    {
        if (!IsVisible) return;
        _outsideClickTimer.Stop();
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(110));
        animation.Completed += (_, _) =>
        {
            Hide();
            DisposeInvocationCapture();
        };
        BeginAnimation(OpacityProperty, animation);
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        if (!_working && !_dragging) HideAnimated();
    }

    private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.ButtonState != MouseButtonState.Pressed || e.ClickCount != 1)
            return;
        if (e.GetPosition(Root).Y > 74 || IsInsideButton(e.OriginalSource as DependencyObject))
            return;

        e.Handled = true;
        _dragging = true;
        try
        {
            DragMove();
            ClampToVisibleArea();
            _settings.SaveMenuPosition(Left, Top);
        }
        catch (InvalidOperationException)
        {
            // The mouse button can be released before Windows begins the native move loop.
        }
        finally
        {
            _dragging = false;
            _mouseWasPressed = Forms.Control.MouseButtons != Forms.MouseButtons.None;
        }
    }

    private static bool IsInsideButton(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is ButtonBase) return true;
            element = VisualTreeHelper.GetParent(element);
        }
        return false;
    }

    private bool IsPositionOnScreen(double left, double top, Forms.Screen screen)
    {
        var menuBounds = new System.Drawing.Rectangle((int)left, (int)top, (int)Width, (int)Height);
        var intersection = System.Drawing.Rectangle.Intersect(menuBounds, screen.WorkingArea);
        return intersection.Width >= 80 && intersection.Height >= 60;
    }

    private void ClampToVisibleArea()
    {
        var center = new System.Drawing.Point((int)(Left + Width / 2), (int)(Top + Height / 2));
        var area = Forms.Screen.FromPoint(center).WorkingArea;
        Left = Math.Clamp(Left, area.Left + 8, area.Right - Width - 8);
        Top = Math.Clamp(Top, area.Top + 8, area.Bottom - Height - 8);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        _outsideClickTimer.Stop();
        DisposeInvocationCapture();
        SettingsRequested?.Invoke();
    }

    private async void Translate_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync("Распознаю экран…", async () =>
        {
            using var shot = TakeInvocationCapture();
            var progressWindow = new TranslationProgressWindow();
            progressWindow.ShowOnMonitor(_invocationPoint);
            progressWindow.Report(7, "Подготавливаю экран");

            try
            {
                var blocks = await progressWindow.RunStageAsync(
                    () => _ocr.RecognizeAsync(shot.Bitmap),
                    12,
                    55,
                    "Распознаю текст");
                if (blocks.Count == 0)
                    throw new TextNotFoundException("На экране не найден текст, который можно перевести.");

                StatusText.Text = "ПЕРЕВОЖУ…";
                progressWindow.Report(58, $"Перевожу {blocks.Count} блоков текста");
                var translationProgress = new Progress<double>(value =>
                    progressWindow.Report(58 + (int)Math.Round(value * 37), "Перевожу текст"));
                var translations = await _translation.TranslateManyAsync(
                    blocks.Select(block => block.Text),
                    _settings.Current.TargetLanguage,
                    translationProgress);

                progressWindow.Report(97, "Формирую слой перевода");
                var overlay = new TranslationOverlayWindow(shot, blocks, translations, _invokedFromFullscreen);
                await progressWindow.CompleteAsync();
                overlay.Show();
            }
            finally
            {
                progressWindow.CloseNow();
            }
        });
    }

    private async void Recognize_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync("Распознаю экран…", async () =>
        {
            using var shot = TakeInvocationCapture();
            var selector = new SelectionWindow(shot, SelectionPurpose.TextRecognition, _invokedFromFullscreen);
            if (selector.ShowDialog() != true || selector.Selection is null) return;
            using var selected = selector.Selection;

            var progressWindow = new TranslationProgressWindow(ProgressOperation.Recognition);
            progressWindow.ShowOnMonitor(_invocationPoint);
            progressWindow.Report(7, "Подготавливаю экран");

            try
            {
                var blocks = await progressWindow.RunStageAsync(
                    () => _ocr.RecognizeAsync(selected),
                    12,
                    92,
                    "Распознаю текст");
                if (blocks.Count == 0)
                    throw new TextNotFoundException("В выбранной области не удалось распознать текст.");

                progressWindow.Report(97, "Подготавливаю результат");
                var resultWindow = new OcrResultWindow(string.Join(Environment.NewLine, blocks.Select(block => block.Text)));
                await progressWindow.CompleteAsync();
                resultWindow.Show();
            }
            finally
            {
                progressWindow.CloseNow();
            }
        });
    }

    private async void Lens_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _outsideClickTimer.Stop();
        await Task.Delay(120);
        try
        {
            using var shot = TakeInvocationCapture();
            var selector = new SelectionWindow(shot, SelectionPurpose.ImageSearch, _invokedFromFullscreen);
            if (selector.ShowDialog() != true || selector.Selection is null) return;
            using var selected = selector.Selection;
            await _lens.SearchAsync(selected);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ekrayvo", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private async void Screenshot_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync("Выберите область…", async () =>
        {
            using var shot = TakeInvocationCapture();
            var selector = new SelectionWindow(shot, SelectionPurpose.Screenshot, _invokedFromFullscreen);
            if (selector.ShowDialog() != true || selector.Selection is null) return;

            using var selected = selector.Selection;
            await ClipboardService.CopyImageAsync(selected);
            new ScreenshotCopiedWindow().ShowOnMonitor(_invocationPoint);
        });
    }

    private async Task RunAsync(string status, Func<Task> action)
    {
        if (_working) return;
        _working = true;
        _outsideClickTimer.Stop();
        StatusText.Text = status.ToUpperInvariant();
        IsEnabled = false;
        Hide();
        await Task.Delay(120);
        try { await action(); }
        catch (TextNotFoundException ex)
        {
            new TextNotFoundWindow(ex.Message).ShowOnMonitor(_invocationPoint);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ekrayvo", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally
        {
            IsEnabled = true;
            _working = false;
            StatusText.Text = _settings.Current.Hotkey.ToUpperInvariant();
        }
    }

    private ScreenCapture TakeInvocationCapture()
    {
        var capture = _invocationCapture;
        _invocationCapture = null;
        return capture ?? _capture.CaptureMonitorAt(_invocationPoint);
    }

    private void DisposeInvocationCapture()
    {
        _invocationCapture?.Dispose();
        _invocationCapture = null;
    }

    private void OutsideClickTimer_Tick(object? sender, EventArgs e)
    {
        if (!IsVisible || _working || _dragging) return;
        var isPressed = Forms.Control.MouseButtons != Forms.MouseButtons.None;
        if (isPressed && !_mouseWasPressed && !WindowActivationService.ContainsScreenPoint(this, Forms.Cursor.Position))
        {
            HideAnimated();
        }
        _mouseWasPressed = isPressed;
    }
}
