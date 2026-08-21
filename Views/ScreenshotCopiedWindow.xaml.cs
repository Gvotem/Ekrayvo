using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Ekrayvo.Services;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Views;

public partial class ScreenshotCopiedWindow : Window
{
    private readonly DispatcherTimer _closeTimer = new() { Interval = TimeSpan.FromMilliseconds(1350) };

    public ScreenshotCopiedWindow()
    {
        InitializeComponent();
        WindowActivationService.SetPreventActivation(this, true);
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            CloseAnimated();
        };
        Closed += (_, _) => _closeTimer.Stop();
    }

    public void ShowOnMonitor(Drawing.Point point)
    {
        var area = Forms.Screen.FromPoint(point).WorkingArea;
        Left = area.Left + (area.Width - Width) / 2d;
        Top = area.Top + 24;
        Show();

        Card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = easing });
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = easing });
        _closeTimer.Start();
    }

    private void CloseAnimated()
    {
        var animation = new DoubleAnimation(Card.Opacity, 0, TimeSpan.FromMilliseconds(130));
        animation.Completed += (_, _) => Close();
        Card.BeginAnimation(OpacityProperty, animation);
    }
}
