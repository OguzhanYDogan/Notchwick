using GlassNotch.Core.Power;

namespace GlassNotch.Tests;

public class PowerModesTests
{
    [Theory]
    [InlineData(PowerMode.BestEfficiency)]
    [InlineData(PowerMode.Balanced)]
    [InlineData(PowerMode.BestPerformance)]
    public void RoundTrip_AllModes(PowerMode mode) =>
        Assert.Equal(mode, PowerModes.FromGuid(PowerModes.ToGuid(mode)));

    [Fact]
    public void Guids_MatchWindowsOverlaySchemes()
    {
        Assert.Equal(Guid.Parse("961cc777-2547-4f9d-8174-7d86181b8a7a"), PowerModes.ToGuid(PowerMode.BestEfficiency));
        Assert.Equal(Guid.Empty, PowerModes.ToGuid(PowerMode.Balanced));
        Assert.Equal(Guid.Parse("ded574b5-45a0-4f42-8737-46345c09c238"), PowerModes.ToGuid(PowerMode.BestPerformance));
    }

    [Fact]
    public void UnknownGuid_IsBalanced() =>
        Assert.Equal(PowerMode.Balanced, PowerModes.FromGuid(Guid.NewGuid()));
}
