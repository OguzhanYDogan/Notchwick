using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public class AccentShadesTests
{
    /// <summary>Windows accents from very dark to very bright, and the extremes.</summary>
    private static readonly string[] Accents =
        ["#000000", "#00B7C3", "#00D5E1", "#FFB900", "#FFF100", "#E81123", "#0078D4", "#107C10", "#881798", "#4C4A48", "#FFFFFF"];

    public static TheoryData<string, string> Cases()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in ThemeCatalog.All) foreach (var accent in Accents) data.Add(theme.Key, accent);
        return data;
    }

    [Theory, MemberData(nameof(Cases))]
    public void Any_accent_is_visible_and_readable(string key, string accent)
    {
        var theme = ThemeCatalog.Find(key);
        var a = AccentShades.For(accent, theme);
        Assert.True(Contrast.Ratio(a.Color, theme.Background) >= 3, "fill");
        Assert.True(Contrast.Ratio(a.On, a.Color) >= 4.5, $"on fill {Contrast.Ratio(a.On, a.Color):0.0}");
        Assert.True(Contrast.Ratio(theme.Text, Contrast.Mix(theme.Background, a.Color, a.Soft)) >= 7, "tint");
        Assert.True(Contrast.Ratio(theme.Text, Contrast.Mix(theme.Background, a.Color, a.SoftHover)) >= 5.5, "hover tint");
    }

    [Theory, MemberData(nameof(Cases))]
    public void The_themes_text_can_be_read_on_accent_glass(string key, string accent)
    {
        var theme = ThemeCatalog.Find(key);
        Assert.True(Contrast.Ratio(theme.Text, AccentShades.For(accent, theme).Glass) >= (theme.IsLight ? 6 : 3.5));
    }

    [Fact]
    public void A_fitting_accent_is_kept() => Assert.Equal("#00D5E1", AccentShades.For("#00D5E1", ThemeCatalog.Find("black")).Color);
}
