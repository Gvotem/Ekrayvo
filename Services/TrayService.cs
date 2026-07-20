using System.Drawing;
using System.Windows;
using Ekrayvo.Views;
using Forms = System.Windows.Forms;

namespace Ekrayvo.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Icon _trayIcon;
    private TrayMenuWindow? _menu;
    private bool _disposed;

    public event Action? OpenSettings;
    public event Action? Restart;
    public event Action? Exit;

    public TrayService()
    {
        _trayIcon = LoadApplicationIcon();
        _icon = new Forms.NotifyIcon
        {
            Text = "Ekrayvo — Alt+Q",
            Icon = _trayIcon,
            Visible = true
        };
        _icon.MouseUp += Icon_MouseUp;
    }

    private void Icon_MouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button is not (Forms.MouseButtons.Left or Forms.MouseButtons.Right)) return;
        System.Windows.Application.Current.Dispatcher.BeginInvoke(ShowMenu);
    }

    private void ShowMenu()
    {
        if (_disposed) return;
        if (_menu is { IsVisible: true })
        {
            _menu.CloseAnimated();
            return;
        }

        _menu = new TrayMenuWindow();
        _menu.SettingsRequested += () => OpenSettings?.Invoke();
        _menu.RestartRequested += () => Restart?.Invoke();
        _menu.ExitRequested += () => Exit?.Invoke();
        _menu.Closed += (_, _) => _menu = null;
        _menu.ShowAt(Forms.Cursor.Position);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _menu?.Close();
        _icon.Visible = false;
        _icon.Dispose();
        _trayIcon.Dispose();
    }

    private static Icon LoadApplicationIcon()
    {
        try
        {
            if (Environment.ProcessPath is { } executablePath)
            {
                using var associatedIcon = Icon.ExtractAssociatedIcon(executablePath);
                if (associatedIcon is not null) return (Icon)associatedIcon.Clone();
            }
        }
        catch
        {
            // The tray must remain available even if Windows cannot read the executable icon.
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}
