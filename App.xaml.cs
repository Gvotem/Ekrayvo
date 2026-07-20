using System.Threading;
using System.Windows;
using Ekrayvo.Services;
using Ekrayvo.Views;

namespace Ekrayvo;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstance;
    private SettingsService? _settings;
    private HotkeyService? _hotkey;
    private TrayService? _tray;
    private MainMenuWindow? _menu;
    private Window? _hotkeyHost;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _singleInstance = new Mutex(true, "Ekrayvo.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Ekrayvo уже запущен.", "Ekrayvo");
            Shutdown();
            return;
        }

        _settings = new SettingsService();
        _settings.Load();
        _menu = new MainMenuWindow(_settings);
        _menu.SettingsRequested += OpenSettings;

        _hotkeyHost = new Window
        {
            Width = 1,
            Height = 1,
            Left = -10000,
            Top = -10000,
            Opacity = 0,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None
        };
        _hotkeyHost.Show();
        _hotkeyHost.Hide();

        _hotkey = new HotkeyService(_hotkeyHost);
        _hotkey.Pressed += ToggleMenu;
        RegisterConfiguredHotkey(showErrors: true);

        _tray = new TrayService();
        _tray.OpenSettings += OpenSettings;
        _tray.Restart += RestartApplication;
        _tray.Exit += ExitApplication;
    }

    private void ToggleMenu()
    {
        Dispatcher.Invoke(() =>
        {
            if (_menu is null) return;
            if (_menu.IsVisible) _menu.HideAnimated();
            else _menu.ShowAtCursor();
        });
    }

    private void OpenSettings()
    {
        Dispatcher.Invoke(() =>
        {
            try
            {
                _menu?.Hide();
                if (_settings is null) return;
                var window = new SettingsWindow(_settings) { Owner = null };
                if (window.ShowDialog() == true)
                {
                    _hotkey?.Unregister();
                    RegisterConfiguredHotkey(showErrors: true);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Не удалось открыть настройки. Приложение продолжит работать.\n\n{ex.Message}",
                    "Ekrayvo",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        });
    }

    private void RegisterConfiguredHotkey(bool showErrors)
    {
        if (_hotkey is null || _settings is null) return;
        if (!_hotkey.Register(_settings.Current.Hotkey) && showErrors)
            MessageBox.Show("Не удалось зарегистрировать горячую клавишу. Возможно, она занята другой программой.", "Ekrayvo");
    }

    private void RestartApplication()
    {
        var exe = Environment.ProcessPath;
        ExitApplication();
        if (exe is not null) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true });
    }

    private void ExitApplication()
    {
        Dispatcher.Invoke(() =>
        {
            foreach (Window window in Windows) window.Close();
            _hotkey?.Dispose();
            _tray?.Dispose();
            _singleInstance?.ReleaseMutex();
            _singleInstance?.Dispose();
            Shutdown();
        });
    }
}
