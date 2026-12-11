using GlassNotch.Core.Display;
using GlassNotch.Core.Geometry;
using Xunit;

namespace GlassNotch.Tests;

public class FullscreenDetectorTests
{
    private static readonly Rect Monitor = new(0, 0, 1920, 1080);

    [Fact]
    public void CoversMonitor_IsFullscreen()
        => Assert.True(FullscreenDetector.IsFullscreen(new Rect(0, 0, 1920, 1080), Monitor, isShellWindow: false));

    [Fact]
    public void LargerThanMonitor_IsFullscreen() // some games and borderless windows overhang the edges
        => Assert.True(FullscreenDetector.IsFullscreen(new Rect(-8, -8, 1936, 1096), Monitor, isShellWindow: false));

    [Fact]
    public void Smaller_IsNot()
        => Assert.False(FullscreenDetector.IsFullscreen(new Rect(0, 0, 1920, 1020), Monitor, isShellWindow: false));

    [Fact]
    public void ShellWindow_IsNot()
        => Assert.False(FullscreenDetector.IsFullscreen(new Rect(0, 0, 1920, 1080), Monitor, isShellWindow: true));

    [Fact]
    public void CoversWithOffsetMonitor_IsFullscreen()
        => Assert.True(FullscreenDetector.IsFullscreen(new Rect(-1920, 0, 1920, 1080), new Rect(-1920, 0, 1920, 1080), isShellWindow: false));

    [Fact]
    public void WindowOnAnotherMonitor_IsNot()
        => Assert.False(FullscreenDetector.IsFullscreen(new Rect(-1920, 0, 1920, 1080), Monitor, isShellWindow: false));
}
