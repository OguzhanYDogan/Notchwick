namespace GlassNotch.Core.Settings;

/// <summary>Allowed ranges for values edited in the settings tab.</summary>
public static class SettingsRules
{
    public const int ClipboardLimitMin = 50, ClipboardLimitMax = 500, ClipboardLimitStep = 50;

    public static int ClipboardLimit(int value)
    {
        var snapped = (int)Math.Round(value / (double)ClipboardLimitStep, MidpointRounding.AwayFromZero) * ClipboardLimitStep;
        return Math.Clamp(snapped, ClipboardLimitMin, ClipboardLimitMax);
    }
}

/// <summary>The "Run at sign-in" registry value (HKCU\...\Run, name "GlassNotch").</summary>
public static class StartupEntry
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "GlassNotch";

    public static string Command(string exePath) => $"\"{exePath}\"";

    /// <summary>True when the stored command starts this exe (quotes and case ignored).</summary>
    public static bool PointsTo(string? value, string exePath)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var path = value.Trim();
        path = path.StartsWith('"') ? path[1..(path.IndexOf('"', 1) is var end and > 0 ? end : path.Length)] : path;
        return string.Equals(path, exePath, StringComparison.OrdinalIgnoreCase);
    }
}
