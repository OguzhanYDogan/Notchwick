using GlassNotch.Core.Geometry;
using Xunit;

namespace GlassNotch.Tests;

public class NotchHoverTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(5);

    [Fact]
    public void Hover_opened_notch_closes_after_the_cursor_leaves()
        => Assert.True(NotchHover.ShouldClose(inside: false, pinned: false, awaitingVisit: false, outsideFor: Long));

    [Fact]
    public void Notch_opened_by_hotkey_stays_open_until_the_cursor_has_visited()
        => Assert.False(NotchHover.ShouldClose(inside: false, pinned: false, awaitingVisit: true, outsideFor: Long));

    [Fact]
    public void Pinned_notch_never_closes_on_its_own()
        => Assert.False(NotchHover.ShouldClose(inside: false, pinned: true, awaitingVisit: false, outsideFor: Long));

    [Fact]
    public void Short_exits_are_ignored()
        => Assert.False(NotchHover.ShouldClose(inside: false, pinned: false, awaitingVisit: false, outsideFor: TimeSpan.FromMilliseconds(100)));

    [Fact]
    public void Cursor_inside_keeps_it_open()
        => Assert.False(NotchHover.ShouldClose(inside: true, pinned: false, awaitingVisit: false, outsideFor: TimeSpan.Zero));
}
