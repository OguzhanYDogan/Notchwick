using GlassNotch.Core.Media;
using Xunit;

namespace GlassNotch.Tests;

public class VinylSpinTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Starts_still()
    {
        var spin = new VinylSpin();
        Assert.Equal(0, spin.Speed(S(5)));
        Assert.False(spin.IsMoving(S(5)));
    }

    [Fact]
    public void Spins_up_over_1_6_seconds_easing_in_and_out()
    {
        var spin = new VinylSpin();
        spin.RampTo(1, S(10));
        Assert.Equal(0, spin.Speed(S(10)), 3);
        Assert.Equal(0.5, spin.Speed(S(10.8)), 3);   // half way in time is half speed (symmetric ease)
        Assert.True(spin.Speed(S(10.2)) < 0.125);     // starts gently
        Assert.Equal(1, spin.Speed(S(11.6)), 3);
        Assert.Equal(1, spin.Speed(S(20)), 3);
    }

    [Fact]
    public void Slows_down_over_1_4_seconds_and_says_when_it_stops()
    {
        var spin = new VinylSpin();
        spin.RampTo(1, S(0));
        spin.RampTo(0, S(10));
        Assert.Equal(1, spin.Speed(S(10)), 3);
        Assert.Equal(0, spin.Speed(S(11.4)), 3);
        Assert.Equal(S(11.4), spin.StopsAt);
        Assert.False(spin.IsMoving(S(11.5)));
    }

    [Fact]
    public void Changing_its_mind_mid_ramp_continues_from_the_current_speed()
    {
        var spin = new VinylSpin();
        spin.RampTo(1, S(0));
        var mid = spin.Speed(S(0.8));
        spin.RampTo(0, S(0.8));
        Assert.Equal(mid, spin.Speed(S(0.8)), 6);
        Assert.Null(new VinylSpin().StopsAt);
    }

    [Fact]
    public void Spinning_up_again_cancels_the_stop()
    {
        var spin = new VinylSpin();
        spin.RampTo(1, S(0));
        spin.RampTo(0, S(5));
        spin.RampTo(1, S(5.5));
        Assert.Null(spin.StopsAt);
        Assert.True(spin.IsMoving(S(30)));
    }

    [Theory]
    [InlineData(0, 1, 1, 60)]      // a turn every 6 s: 60° per second at full speed
    [InlineData(350, 0.5, 1, 20)]  // wraps past 360
    [InlineData(90, 0, 1, 90)]     // still
    public void Angle_advances_with_speed(double angle, double speed, double seconds, double expected)
        => Assert.Equal(expected, VinylSpin.Advance(angle, speed, seconds), 6);
}
