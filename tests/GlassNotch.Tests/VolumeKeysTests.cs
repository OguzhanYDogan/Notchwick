using GlassNotch.Core.Media;
using Xunit;

namespace GlassNotch.Tests;

public class VolumeKeysTests
{
    [Theory]
    [InlineData(0xAFu, VolumeKey.Up)]
    [InlineData(0xAEu, VolumeKey.Down)]
    [InlineData(0xADu, VolumeKey.Mute)]
    [InlineData(0xB3u, VolumeKey.None)] // play/pause passes through
    [InlineData(0x41u, VolumeKey.None)] // 'A'
    public void From_recognises_only_the_volume_keys(uint vk, VolumeKey expected)
        => Assert.Equal(expected, VolumeKeys.From(vk));

    [Theory]
    [InlineData(37, 38)]
    [InlineData(38, 40)]
    [InlineData(99, 100)]
    [InlineData(100, 100)]
    public void Up_steps_to_the_next_even_level(int level, int expected)
        => Assert.Equal((expected, false), VolumeKeys.Apply(level, false, VolumeKey.Up));

    [Theory]
    [InlineData(37, 36)]
    [InlineData(38, 36)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public void Down_steps_to_the_previous_even_level(int level, int expected)
        => Assert.Equal((expected, false), VolumeKeys.Apply(level, false, VolumeKey.Down));

    [Fact]
    public void Mute_toggles_and_keeps_the_level()
    {
        Assert.Equal((50, true), VolumeKeys.Apply(50, false, VolumeKey.Mute));
        Assert.Equal((50, false), VolumeKeys.Apply(50, true, VolumeKey.Mute));
    }

    [Fact]
    public void While_muted_up_unmutes_and_down_stays_muted()
    {
        Assert.Equal((52, false), VolumeKeys.Apply(50, true, VolumeKey.Up));
        Assert.Equal((48, true), VolumeKeys.Apply(50, true, VolumeKey.Down));
    }

    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(false, false, true, false)] // setting off
    [InlineData(true, true, true, false)]   // full-screen app: Windows shows its own
    [InlineData(true, false, false, false)] // no output device
    public void Intercepts_only_when_the_notch_can_show_it(bool enabled, bool fullscreen, bool hasOutput, bool expected)
        => Assert.Equal(expected, VolumeKeys.Intercepts(enabled, fullscreen, hasOutput));
}
