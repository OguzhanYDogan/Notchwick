using GlassNotch.Core.Media;
using Xunit;

namespace GlassNotch.Tests;

public class VolumeGlyphTests
{
    [Theory]
    [InlineData(0, "")]    // speaker, no waves
    [InlineData(0.4, "")]  // rounds to 0
    [InlineData(1, "")]    // one wave
    [InlineData(33, "")]
    [InlineData(34, "")]   // two waves
    [InlineData(66, "")]
    [InlineData(67, "")]   // three waves
    [InlineData(100, "")]
    public void Picks_wave_count_by_level(double percent, string glyph) =>
        Assert.Equal(glyph, VolumeGlyph.For(percent));

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void Muted_shows_the_crossed_speaker_whatever_the_level(double percent)
        => Assert.Equal("", VolumeGlyph.For(percent, muted: true));

    [Fact]
    public void Not_muted_keeps_the_waves() => Assert.Equal(VolumeGlyph.For(80), VolumeGlyph.For(80, muted: false));
}
