namespace Ekrayvo.Models;

public sealed class AppSettings
{
    public string Hotkey { get; set; } = "Alt + Q";
    public string TargetLanguage { get; set; } = "ru";
    public bool StartWithWindows { get; set; }
    public double? MenuLeft { get; set; }
    public double? MenuTop { get; set; }
}
