namespace GlassNotch.Core.Geometry;

/// <summary>Device-independent rectangle (WPF DIPs).</summary>
public readonly record struct Rect(double X, double Y, double Width, double Height);

public static class NotchGeometry
{
    /// <summary>Rectangle of the given size centered horizontally on the top edge of the screen.</summary>
    public static Rect TopCenter(Rect screenDip, double width, double height) =>
        new(screenDip.X + (screenDip.Width - width) / 2, screenDip.Y, width, height);

    /// <summary>Rectangle centered horizontally, sitting <paramref name="bottomGap"/> above the bottom edge.</summary>
    public static Rect BottomCenter(Rect areaDip, double width, double height, double bottomGap) =>
        new(areaDip.X + (areaDip.Width - width) / 2, areaDip.Y + areaDip.Height - bottomGap - height, width, height);
}
