using System.Windows;
using System.Windows.Media.Animation;
using Ekrayvo.Services;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Views;

public partial class TextNotFoundWindow : Window
{
    private bool _closing;

    public TextNotFoundWindow(string description)
    {
        InitializeComponent();
        DescriptionText.Text = description;
        WindowActivationService.PreventActivation(this);
    }

    public void ShowOnMonitor(System.Drawing.Point point)
    {
        var area = Forms.Screen.FromPoint(point).WorkingArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        Opacity = 0;
        CardScale.ScaleX = CardScale.ScaleY = 0.96;
        Show();

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(155))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        var scale = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scale);
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scale);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => CloseAnimated();

    private void CloseAnimated()
    {
        if (_closing) return;
        _closing = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(105));
        animation.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, animation);
    }
}
