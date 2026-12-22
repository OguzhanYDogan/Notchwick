namespace Notchwick.Core.Settings;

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

/// <summary>The "Run at sign-in" registry value (HKCU\...\Run, name "Notchwick").</summary>
public static class StartupEntry
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "Notchwick";

    /// <summary>The value written under the app's former name, and where Windows notes one switched off in Task Manager.</summary>
    public const string LegacyValueName = "GlassNotch";
    public const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    /// <summary>
    /// Whether an entry under the old name was really on: present, and not switched off in Task Manager (an odd
    /// first byte in <see cref="ApprovedKey"/>).
    /// </summary>
    public static bool CarryOver(string? legacyCommand, byte[]? approved)
        => !string.IsNullOrWhiteSpace(legacyCommand) && (approved is not { Length: > 0 } || approved[0] % 2 == 0);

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
