namespace Notchwick.Core.Settings;

public class AppSettings
{
    public bool TaskbarEnabled { get; set; } = true;
    public double TaskbarHeight { get; set; } = 56;
    public double TaskbarCornerRadius { get; set; } = 18;
    public double TaskbarOpacity { get; set; } = 0.9;
    public bool TaskbarBlur { get; set; } = true;
    public double TaskbarBottomGap { get; set; } = 8;
    public double TaskbarIconSize { get; set; } = 32;
    public bool StartWithWindows { get; set; }
    public bool HideWindowsBanners { get; set; }
    /// <summary>Volume keys show the level in the notch instead of the Windows indicator.</summary>
    public bool VolumeOsd { get; set; } = true;
    /// <summary>The Windows taskbar takes a shade of the theme.</summary>
    public bool TintTaskbar { get; set; }
    /// <summary>The open notch bends a picture of the desktop behind it, taken each time it opens.</summary>
    public bool GlassRefraction { get; set; } = true;
    /// <summary>GitHub is asked once a day for the latest version.</summary>
    public bool CheckForUpdates { get; set; } = true;
    public int ClipboardLimit { get; set; } = 200;
    /// <summary>A key of AlarmSound; null or unknown is the default.</summary>
    public string? AlarmSound { get; set; }
    /// <summary>A key of ThemeCatalog. A string, so an unknown value cannot make the whole file unreadable.</summary>
    public string? Theme { get; set; } = Themes.ThemeCatalog.Default;
}
