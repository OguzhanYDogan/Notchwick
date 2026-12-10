namespace GlassNotch.Core.Geometry;

/// <summary>When an expanded notch collapses by itself.</summary>
public static class NotchHover
{
    public static readonly TimeSpan CloseDelay = TimeSpan.FromMilliseconds(400);

    /// <param name="awaitingVisit">
    /// Opened without the cursor (hotkey, tray menu): it stays open until the cursor has been inside once,
    /// otherwise it would close at once because the cursor is elsewhere.
    /// </param>
    public static bool ShouldClose(bool inside, bool pinned, bool awaitingVisit, TimeSpan outsideFor)
        => !inside && !pinned && !awaitingVisit && outsideFor >= CloseDelay;
}
