using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Ekrayvo.Models;
using Ekrayvo.Services;

namespace Ekrayvo.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;

    public SettingsWindow(SettingsService settings)
    {
        InitializeComponent();
        _settings = settings;
        HotkeyBox.Text = settings.Current.Hotkey;
        LanguageBox.SelectedValue = settings.Current.TargetLanguage;
        if (LanguageBox.SelectedIndex < 0) LanguageBox.SelectedIndex = 0;
        AutostartBox.IsChecked = settings.Current.StartWithWindows;
        Loaded += (_, _) => Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() => WindowActivationService.ForceActivate(this)));
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                DialogResult = false;
            }
        };
    }

    private void HotkeyBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        var modifiers = Keyboard.Modifiers;
        if (modifiers == ModifierKeys.None) return;
        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(key.ToString());
        HotkeyBox.Text = string.Join(" + ", parts);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!HotkeyService.TryParse(HotkeyBox.Text, out _, out _))
        {
            MessageBox.Show("Нажмите сочетание модификатора и клавиши, например Alt + Q.", "Горячая клавиша");
            return;
        }
        _settings.Save(new AppSettings
        {
            Hotkey = HotkeyBox.Text,
            TargetLanguage = LanguageBox.SelectedValue?.ToString() ?? "ru",
            StartWithWindows = AutostartBox.IsChecked == true,
            MenuLeft = _settings.Current.MenuLeft,
            MenuTop = _settings.Current.MenuTop
        });
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.ButtonState != MouseButtonState.Pressed || e.ClickCount != 1)
            return;

        e.Handled = true;
        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // The mouse button can be released before Windows begins the native move loop.
        }
    }
}
