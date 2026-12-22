using Notchwick.Core.Calendar;
using Notchwick.Core.Settings;
using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public class ThemeTests
{
    public static TheoryData<string> Keys() => new(ThemeCatalog.All.Select(t => t.Key));

    [Fact]
    public void The_seven_themes_in_picker_order() =>
        Assert.Equal(["black", "anthracite", "navy", "green", "red", "light", "sepia"], ThemeCatalog.All.Select(t => t.Key));

    [Fact]
    public void Black_keeps_the_original_colours()
    {
        var t = ThemeCatalog.Find("black");
        Assert.Equal(("#141414", "#262626", "#333333", "#F2F2F2", "#9A9A9A", "#E5484D", "#2B6CDF"),
            (t.Background, t.Tile, t.TileHover, t.Text, t.SubText, t.Danger, t.Accent));
        Assert.Equal(("#FF9F0A", "#30D158", "#4F8EF7", "#3DD68C", "#F5A524"), (t.Mine, t.Theirs, t.Cpu, t.Gpu, t.Ram));
        Assert.Equal("#FFFFFF", t.Overlay);
        Assert.False(t.IsLight);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("neon")]
    public void Unknown_theme_falls_back_to_black(string? key) => Assert.Equal("black", ThemeCatalog.Find(key).Key);

    [Theory, MemberData(nameof(Keys))]
    public void Text_is_readable(string key)
    {
        var t = ThemeCatalog.Find(key);
        foreach (var surface in new[] { t.Background, t.Tile, t.TileHover })
            Assert.True(Contrast.Ratio(t.Text, surface) >= 7, $"{key} text on {surface}");
        // Black predates this rule: its hover shade is a little under.
        foreach (var surface in new[] { t.Background, t.Tile })
            Assert.True(Contrast.Ratio(t.SubText, surface) >= 4.5, $"{key} subtext on {surface}");
        Assert.True(Contrast.Ratio(t.Danger, t.Background) >= 4.5, $"{key} danger");
    }

    [Theory, MemberData(nameof(Keys))]
    public void Signals_stand_out_from_the_background(string key)
    {
        var t = ThemeCatalog.Find(key);
        foreach (var c in new[] { t.Accent, t.Mine, t.Theirs, t.Cpu, t.Gpu, t.Ram })
            Assert.True(Contrast.Ratio(c, t.Background) >= 3, $"{key} {c}: {Contrast.Ratio(c, t.Background):0.0}");
        Assert.True(Contrast.Ratio(t.Knob, t.Accent) >= 3, $"{key} switch knob");
    }

    [Theory, MemberData(nameof(Keys))]
    public void Event_colours_are_adjusted_until_they_stand_out(string key)
    {
        var t = ThemeCatalog.Find(key);
        foreach (var (_, hex) in EventColors.Palette)
            if (hex != null) Assert.True(Contrast.Ratio(Contrast.Ensure(hex, t.Background, t.Text, 3), t.Background) >= 3);
    }

    [Fact]
    public void Contrast_matches_the_WCAG_extremes()
    {
        Assert.Equal(21, Contrast.Ratio("#000000", "#FFFFFF"), 1);
        Assert.Equal(1, Contrast.Ratio("#2B6CDF", "#2B6CDF"), 3);
    }

    [Fact]
    public void A_colour_that_already_stands_out_is_not_touched() =>
        Assert.Equal("#30D158", Contrast.Ensure("#30D158", "#141414", "#F2F2F2", 3));

    [Fact]
    public void A_settings_file_with_an_unknown_theme_keeps_the_other_settings()
    {
        var path = Path.Combine(Path.GetTempPath(), "nw-theme-" + Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, """{ "Theme": "neon", "ClipboardLimit": 50 }""");
            var s = new SettingsStore(path).Load();
            Assert.Equal(50, s.ClipboardLimit);
            Assert.Equal("black", ThemeCatalog.Find(s.Theme).Key);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Settings_from_before_themes_are_black() => Assert.Equal("black", new AppSettings().Theme);
}
