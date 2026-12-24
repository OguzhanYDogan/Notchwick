using System.Globalization;

namespace Notchwick.Core.Themes;

/// <summary>The colour laid under the Windows taskbar to go with a theme.</summary>
public static class TaskbarTint
{
    /// <summary>
    /// Null when the taskbar should keep its own look: Windows draws its own dark or light layer on top, so a tint
    /// only looks right in the mode it was made for (the user may have picked the other one; see WindowsModePlan).
    /// </summary>
    public static string? For(ThemePalette theme, bool windowsIsLight) => theme.IsLight == windowsIsLight ? theme.Taskbar : null;

    /// <summary>"#RRGGBB" as the opaque 0xAABBGGRR that Windows expects.</summary>
    public static uint ToAbgr(string hex)
    {
        var rgb = uint.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return 0xFF000000 | (rgb & 0xFF) << 16 | (rgb & 0xFF00) | rgb >> 16;
    }
}
