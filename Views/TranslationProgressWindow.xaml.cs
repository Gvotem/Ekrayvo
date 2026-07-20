using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Views;

public enum ProgressOperation
{
    Translation,
    Recognition
}

public partial class TranslationProgressWindow : Window
{
    private int _percent;
    private bool _closed;

    public TranslationProgressWindow(ProgressOperation operation = ProgressOperation.Translation)
    {
        InitializeComponent();
        if (operation == ProgressOperation.Recognition)
        {
            TitleText.Text = "Распознавание текста";
            StatusText.Text = "Подготавливаю экран";
            IconTile.Background = new SolidColorBrush(Color.FromArgb(36, 27, 200, 255));
            IconTile.BorderBrush = new SolidColorBrush(Color.FromArgb(73, 53, 207, 255));
            OperationIcon.Stroke = new SolidColorBrush(Color.FromRgb(98, 214, 255));
            OperationIcon.Data = Geometry.Parse("M1,6 V2 A1,1 0 0 1 2,1 H6 M12,1 H16 A1,1 0 0 1 17,2 V6 M17,12 V16 A1,1 0 0 1 16,17 H12 M6,17 H2 A1,1 0 0 1 1,16 V12 M5,7 H13 M5,10 H13 M5,13 H10");
        }
        Loaded += (_, _) => ApplyProgress(animated: false);
    }

    public void ShowOnMonitor(System.Drawing.Point invocationPoint)
    {
        var area = Forms.Screen.FromPoint(invocationPoint).WorkingArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        Opacity = 0;
        CardScale.ScaleX = CardScale.ScaleY = 0.97;
        Show();

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        var scale = new DoubleAnimation(0.97, 1, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scale);
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scale);
    }

    public void Report(int percent, string status)
    {
        if (_closed) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => Report(percent, status));
            return;
        }

        _percent = Math.Clamp(Math.Max(_percent, percent), 0, 100);
        StatusText.Text = status;
        PercentText.Text = $"{_percent}%";
        ApplyProgress(animated: true);
    }

    public async Task<T> RunStageAsync<T>(Func<Task<T>> operation, int start, int end, string status)
    {
        Report(start, status);
        var task = operation();
        var displayed = start;

        while (!task.IsCompleted)
        {
            await Task.WhenAny(task, Task.Delay(150));
            if (task.IsCompleted) break;
            displayed = Math.Min(end - 2, displayed + Math.Max(1, (end - displayed) / 10));
            Report(displayed, status);
        }

        var result = await task;
        Report(end, status);
        return result;
    }

    public async Task CompleteAsync()
    {
        Report(100, "Готово");
        await Task.Delay(260);
        if (_closed) return;
        var completion = new TaskCompletionSource<bool>();
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(120));
        animation.Completed += (_, _) =>
        {
            CloseNow();
            completion.TrySetResult(true);
        };
        BeginAnimation(OpacityProperty, animation);
        await completion.Task;
    }

    public void CloseNow()
    {
        if (_closed) return;
        _closed = true;
        Close();
    }

    private void ApplyProgress(bool animated)
    {
        if (!IsLoaded || ProgressTrack.ActualWidth <= 0) return;
        var target = Math.Max(0, (ProgressTrack.ActualWidth - 2) * _percent / 100d);
        if (!animated)
        {
            ProgressFill.BeginAnimation(WidthProperty, null);
            ProgressFill.Width = target;
            return;
        }

        ProgressFill.BeginAnimation(WidthProperty, new DoubleAnimation(ProgressFill.ActualWidth, target, TimeSpan.FromMilliseconds(190))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }
}
