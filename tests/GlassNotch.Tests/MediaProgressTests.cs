using GlassNotch.Core.Media;

namespace GlassNotch.Tests;

public class MediaProgressTests
{
    private static MediaState State(double pos, double dur) =>
        new(true, "t", "a", TimeSpan.FromSeconds(pos), TimeSpan.FromSeconds(dur), true);

    [Fact] public void NoSession_ReturnsEmpty() => Assert.Equal(0, MediaProgress.Fraction(MediaState.Empty));
    [Fact] public void Empty_HasNoSession() => Assert.False(MediaState.Empty.HasSession);
    [Fact] public void ZeroDuration_IsZero() => Assert.Equal(0, MediaProgress.Fraction(State(10, 0)));
    [Fact] public void Halfway_IsHalf() => Assert.Equal(0.5, MediaProgress.Fraction(State(60, 120)), 6);
    [Fact] public void PositionBeyondDuration_ClampsToOne() => Assert.Equal(1, MediaProgress.Fraction(State(200, 120)));
    [Fact] public void NegativePosition_ClampsToZero() => Assert.Equal(0, MediaProgress.Fraction(State(-5, 120)));
    [Fact] public void Format_MinutesSeconds() => Assert.Equal("1:15", MediaProgress.Format(TimeSpan.FromSeconds(75)));
    [Fact] public void Format_WithHours() => Assert.Equal("1:02:05", MediaProgress.Format(TimeSpan.FromSeconds(3725)));
    [Fact] public void Format_Negative_IsZero() => Assert.Equal("0:00", MediaProgress.Format(TimeSpan.FromSeconds(-3)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 90)]
    [InlineData(1, 180)]
    [InlineData(-0.2, 0)]   // dragged past the start
    [InlineData(1.3, 180)]  // dragged past the end
    public void PositionAt_maps_a_point_on_the_bar_to_a_time(double fraction, double expectedSeconds)
        => Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), MediaProgress.PositionAt(fraction, TimeSpan.FromSeconds(180)));

    [Fact]
    public void PositionAt_is_zero_without_a_duration()
        => Assert.Equal(TimeSpan.Zero, MediaProgress.PositionAt(0.5, TimeSpan.Zero));
}
