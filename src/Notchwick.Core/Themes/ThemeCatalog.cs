namespace Notchwick.Core.Themes;

/// <summary>
/// One colour theme, as "#RRGGBB" strings. Selected surfaces are filled with <see cref="Text"/> and written on in
/// <see cref="Background"/>; hover shades, tracks and lines are <see cref="Overlay"/> at a low opacity.
/// <see cref="Taskbar"/> is a stronger shade of the theme: Windows draws its own layer over it (see TaskbarTint).
/// <see cref="LevelTrack"/> colours the empty part of the level bars, whose labels are white in every theme; null leaves
/// it clear, for themes that are dark enough.
/// </summary>
public sealed record ThemePalette(string Key, string Name, bool IsLight,
    string Background, string Tile, string TileHover, string Text, string SubText, string Danger, string Accent,
    string Taskbar, string? LevelTrack = null)
{
    /// <summary>White on dark themes, black on light ones.</summary>
    public string Overlay => IsLight ? "#000000" : "#FFFFFF";

    /// <summary>The knob of a switch, on the accent colour.</summary>
    public string Knob => IsLight ? "#FFFFFF" : Text;

    // Signal colours keep their meaning in every theme; light themes use darker shades of the same hues.
    /// <summary>Call wave: your voice.</summary>
    public string Mine => IsLight ? "#A84A00" : "#FF9F0A";
    /// <summary>Call wave: the others.</summary>
    public string Theirs => IsLight ? "#1A7F37" : "#30D158";
    public string Cpu => IsLight ? "#2563EB" : "#4F8EF7";
    public string Gpu => IsLight ? "#1A7F37" : "#3DD68C";
    public string Ram => IsLight ? "#A84A00" : "#F5A524";
}

public static class ThemeCatalog
{
    public const string Default = "black";

    /// <summary>In the order the settings tab shows them.</summary>
    public static IReadOnlyList<ThemePalette> All { get; } =
    [
        new(Default, "Siyah", false, "#141414", "#262626", "#333333", "#F2F2F2", "#9A9A9A", "#E5484D", "#2B6CDF", "#000000"),
        new("anthracite", "Antrasit", false, "#2B2D31", "#3A3D42", "#464A50", "#F2F2F2", "#B0B4BB", "#FF7A7F", "#4A82EA", "#6A6F78"),
        new("navy", "Koyu mavi", false, "#0E1A2E", "#1A2A45", "#233757", "#EEF3FB", "#93A4C0", "#FF6369", "#3A78E8", "#2F5FB8"),
        new("green", "Koyu yeşil", false, "#0F2018", "#1B3328", "#254435", "#EDF5F0", "#93B0A1", "#FF6369", "#2B6CDF", "#2E9E66"),
        new("red", "Koyu kırmızı", false, "#2A0F13", "#421B21", "#55252C", "#FAEFF0", "#C9A3A8", "#FF8A8E", "#3A78E8", "#C8323F"),
        new("light", "Açık", true, "#F5F5F7", "#E4E4E9", "#D8D8DF", "#1A1A1A", "#5A5B61", "#C62A2F", "#2B6CDF", "#FFFFFF", "#7C8FB5"),
        new("sepia", "Sepya", true, "#F1E4CC", "#E4D3B3", "#D9C5A0", "#3B2A1A", "#664E38", "#B3261E", "#2B6CDF", "#D9A441", "#A07C52"),
    ];

    /// <summary>The theme for a saved key; black for a missing or unknown one.</summary>
    public static ThemePalette Find(string? key) => All.FirstOrDefault(t => t.Key == key) ?? All[0];
}
