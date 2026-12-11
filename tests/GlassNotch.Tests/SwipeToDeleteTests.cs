using GlassNotch.Core.Notifications;
using Xunit;

namespace GlassNotch.Tests;

public class SwipeToDeleteTests
{
    [Theory]
    [InlineData(-5, 0, false)]   // too small: still a click
    [InlineData(-8, 2, true)]    // clearly leftwards
    [InlineData(8, 0, false)]    // rightwards never swipes
    [InlineData(-8, 10, false)]  // mostly vertical
    public void Swipe_starts_only_on_a_clear_leftward_drag(double dx, double dy, bool expected)
        => Assert.Equal(expected, SwipeToDelete.IsStart(dx, dy));

    [Fact]
    public void Row_follows_the_cursor_up_to_the_threshold()
    {
        Assert.Equal(0, SwipeToDelete.Offset(20));
        Assert.Equal(-45, SwipeToDelete.Offset(-45));
        Assert.Equal(-SwipeToDelete.Threshold, SwipeToDelete.Offset(-SwipeToDelete.Threshold));
    }

    [Fact]
    public void Past_the_threshold_the_row_moves_slower()
    {
        var offset = SwipeToDelete.Offset(-SwipeToDelete.Threshold - 100);
        Assert.True(offset < -SwipeToDelete.Threshold);
        Assert.True(offset > -SwipeToDelete.Threshold - 100);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-45, 0.5)]
    [InlineData(-90, 1)]
    [InlineData(-200, 1)]
    public void Ring_fills_with_the_distance(double offset, double expected)
        => Assert.Equal(expected, SwipeToDelete.Progress(offset), 3);

    [Theory]
    [InlineData(-89, false)]
    [InlineData(-90, true)]
    [InlineData(-180, true)]
    public void Released_past_the_threshold_deletes(double offset, bool expected)
        => Assert.Equal(expected, SwipeToDelete.ShouldDelete(offset));

    [Fact]
    public void Dragged_back_after_filling_the_ring_cancels()
        => Assert.False(SwipeToDelete.ShouldDelete(SwipeToDelete.Offset(-40)));
}
