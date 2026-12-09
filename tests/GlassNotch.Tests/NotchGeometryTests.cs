using GlassNotch.Core.Geometry;

namespace GlassNotch.Tests;

public class NotchGeometryTests
{
    [Fact]
    public void TopCenter_CentersHorizontally_AtTop() =>
        Assert.Equal(new Rect(860, 0, 200, 34), NotchGeometry.TopCenter(new Rect(0, 0, 1920, 1080), 200, 34));

    [Fact]
    public void TopCenter_RespectsScreenOffset() =>
        Assert.Equal(new Rect(-1920 + 860, 0, 200, 34), NotchGeometry.TopCenter(new Rect(-1920, 0, 1920, 1080), 200, 34));

    [Theory]
    [InlineData(1.05)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void TopCenter_AtDpi_StaysCentered(double scale)
    {
        var screen = new Rect(0, 0, 1920 / scale, 1080 / scale);
        var r = NotchGeometry.TopCenter(screen, 200, 34);
        Assert.Equal(screen.Width / 2, r.X + r.Width / 2, 3);
        Assert.Equal(0, r.Y);
    }

    [Fact]
    public void BottomCenter_SitsAboveGap() =>
        Assert.Equal(new Rect(560, 1080 - 8 - 56, 800, 56), NotchGeometry.BottomCenter(new Rect(0, 0, 1920, 1080), 800, 56, 8));
}
