using System.Text.Json;
using Ekrayvo.Models;
using Microsoft.Win32;

namespace Ekrayvo.Services;

public sealed class SettingsService
{
    private readonly string _directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ekrayvo");
    private readonly string _legacyDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopAiLens");
    private string FilePath => Path.Combine(_directory, "settings.json");
    private string LegacyFilePath => Path.Combine(_legacyDirectory, "settings.json");
    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (!File.Exists(FilePath) && File.Exists(LegacyFilePath))
            {
                Directory.CreateDirectory(_directory);
                File.Copy(LegacyFilePath, FilePath);
            }

            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            Current = new AppSettings();
        }

        ApplyAutostart(Current.StartWithWindows);
    }

    public void Save(AppSettings settings)
    {
        Current = settings;
        Persist();
        ApplyAutostart(settings.StartWithWindows);
    }

    public void SaveMenuPosition(double left, double top)
    {
        Current.MenuLeft = left;
        Current.MenuTop = top;
        Persist();
    }

    private void Persist()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void ApplyAutostart(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (key is null) return;
        key.DeleteValue("DesktopAiLens", throwOnMissingValue: false);
        if (enabled && Environment.ProcessPath is not null)
            key.SetValue("Ekrayvo", $"\"{Environment.ProcessPath}\"");
        else
            key.DeleteValue("Ekrayvo", throwOnMissingValue: false);
    }
}
