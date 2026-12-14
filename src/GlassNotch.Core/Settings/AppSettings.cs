namespace GlassNotch.Core.Settings;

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
    public int ClipboardLimit { get; set; } = 200;
}
