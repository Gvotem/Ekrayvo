using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Views;

public partial class TrayMenuWindow : Window
{
    private bool _closing;

    public event Action? SettingsRequested;
    public event Action? RestartRequested;
    public event Action? ExitRequested;

    public TrayMenuWindow()
    {
        InitializeComponent();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) CloseAnimated();
        };
    }

    public void ShowAt(System.Drawing.Point point)
    {
        var area = Forms.Screen.FromPoint(point).WorkingArea;
        Left = Math.Clamp(point.X - Width + 18, area.Left + 8, area.Right - Width - 8);
        Top = point.Y - Height - 8 >= area.Top
            ? point.Y - Height - 8
            : Math.Min(area.Bottom - Height - 8, point.Y + 8);

        Opacity = 0;
        MenuScale.ScaleX = MenuScale.ScaleY = 0.96;
        Show();
        Activate();

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(145))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        var scaleAnimation = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(165))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        MenuScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scaleAnimation);
        MenuScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scaleAnimation);
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => CloseAndInvoke(SettingsRequested);

    private void Restart_Click(object sender, RoutedEventArgs e) => CloseAndInvoke(RestartRequested);

    private void Exit_Click(object sender, RoutedEventArgs e) => CloseAndInvoke(ExitRequested);

    private void Window_Deactivated(object sender, EventArgs e) => CloseAnimated();

    private void CloseAndInvoke(Action? action)
    {
        if (_closing) return;
        _closing = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(85));
        animation.Completed += (_, _) =>
        {
            Close();
            action?.Invoke();
        };
        BeginAnimation(OpacityProperty, animation);
    }

    public void CloseAnimated()
    {
        if (_closing) return;
        _closing = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(95));
        animation.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, animation);
    }
}
