namespace Notchwick.Core.Themes;

/// <summary>
/// An accent colour of any hue made to fit a theme: Color for filled parts, On for text and icons on them, and how
/// strongly it may tint a surface that carries normal text (0–1), at rest and on hover.
/// </summary>
public sealed record AccentShades(string Color, string On, double Soft, double SoftHover)
{
    // Nearly black: with a lighter dark, neither would reach 4.5 on a middle grey.
    private const string Dark = "#050505", Light = "#FFFFFF";

    public static AccentShades For(string accent, ThemePalette theme)
    {
        var color = Contrast.Ensure(accent, theme.Background, theme.Text, 3);
        var on = Contrast.Ratio(Dark, color) >= 4.5 || Contrast.Ratio(Dark, color) >= Contrast.Ratio(Light, color) ? Dark : Light;
        return new(color, on, Tint(color, theme, 0.25, 7), Tint(color, theme, 0.35, 5.5));
    }

    /// <summary>The wanted tint, or less if the theme's text would not be readable on it.</summary>
    private static double Tint(string color, ThemePalette theme, double wanted, double contrast)
    {
        var tint = wanted;
        while (tint > 0.1 && Contrast.Ratio(theme.Text, Contrast.Mix(theme.Background, color, tint)) < contrast) tint -= 0.01;
        return tint;
    }
}
