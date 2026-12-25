using Notchwick.Core.Glass;
using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public class BackdropTests
{
    private static byte[] Fill(int width, int height, byte grey) =>
        Enumerable.Repeat(new[] { grey, grey, grey, (byte)0 }, width * height).SelectMany(p => p).ToArray();

    [Fact]
    public void Closed_notch_is_covered_by_the_row_below_it()
    {
        var pixels = Fill(8, 4, 200);
        for (var y = 0; y < 2; y++) for (var x = 2; x < 6; x++) pixels[(y * 8 + x) * 4] = 0;
        Backdrop.HideNotch(pixels, 8, 4, 2, 6, 2);
        Assert.Equal(Fill(8, 4, 200), pixels);
    }

    [Fact]
    public void Notch_larger_than_the_picture_changes_nothing()
    {
        var pixels = Fill(4, 4, 9);
        Backdrop.HideNotch(pixels, 4, 4, -5, 50, 4);
        Assert.Equal(Fill(4, 4, 9), pixels);
    }

    [Fact]
    public void Soften_shrinks_and_keeps_a_flat_colour()
    {
        var (pixels, width, height) = Backdrop.Soften(Fill(33, 18, 77), 33, 18);
        Assert.Equal((8, 4), (width, height));
        Assert.All(pixels.Chunk(4), p => Assert.Equal([77, 77, 77, 255], p));
    }

    public static TheoryData<string, byte> ThemesOnGreys()
    {
        var data = new TheoryData<string, byte>();
        foreach (var theme in ThemeCatalog.All) foreach (byte grey in new byte[] { 0, 128, 255 }) data.Add(theme.Key, grey);
        return data;
    }

    [Theory, MemberData(nameof(ThemesOnGreys))]
    public void Secondary_text_stays_readable_on_the_glass(string key, byte grey)
    {
        var theme = ThemeCatalog.Find(key);
        var tint = Backdrop.Tint(Fill(2, 2, grey), theme);
        Assert.InRange(tint, Backdrop.MinTint, Backdrop.MaxTint);
        var background = Convert.FromHexString(theme.Background[1..]);
        // On a tile, where the glass is shaded a little more
        var overlay = Convert.FromHexString(theme.Overlay[1..]);
        var mixed = "#" + Convert.ToHexString(background.Select((c, i) =>
        {
            var glass = grey + (c - grey) * tint;
            return (byte)Math.Round(glass + (overlay[i] - glass) * Backdrop.TileShade(theme));
        }).ToArray());
        Assert.True(Contrast.Ratio(theme.SubText, mixed) >= 4.4, $"{Contrast.Ratio(theme.SubText, mixed):0.00} on {mixed}");
    }

    [Fact]
    public void Dark_desktop_needs_the_least_tint_on_a_dark_theme()
        => Assert.Equal(Backdrop.MinTint, Backdrop.Tint(Fill(2, 2, 0), ThemeCatalog.Find("black")));
}
