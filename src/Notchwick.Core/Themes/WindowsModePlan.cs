namespace Notchwick.Core.Themes;

/// <summary>What Windows' mode (SystemUsesLightTheme: 1 light, 0 dark, null not set) was, and what the app made it.</summary>
public sealed record WindowsModeBackup(int? Original, int Written);

/// <summary>One change: whether to write, the value (null removes it), and what to remember afterwards.</summary>
public sealed record WindowsModeStep(bool Write, int? Value, WindowsModeBackup? Backup);

/// <summary>
/// Windows' light or dark mode follows the theme while the taskbar does. A value other than the one written means
/// the user changed it in Windows: that one is then the original.
/// </summary>
public static class WindowsModePlan
{
    public static bool IsLight(int? value) => value == 1;

    public static WindowsModeStep Follow(bool light, int? current, WindowsModeBackup? backup)
    {
        var ours = backup != null && backup.Written == current;
        if (IsLight(current) == light) return new(false, null, ours ? backup : null);
        var original = ours ? backup!.Original : current;
        if (IsLight(original) == light) return new(true, original, null);
        var value = light ? 1 : 0;
        return new(true, value, new(original, value));
    }

    public static WindowsModeStep Restore(int? current, WindowsModeBackup? backup) =>
        backup != null && backup.Written == current ? new(true, backup.Original, null) : new(false, null, null);
}
