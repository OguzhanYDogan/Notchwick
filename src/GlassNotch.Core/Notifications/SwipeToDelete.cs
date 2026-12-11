namespace GlassNotch.Core.Notifications;

/// <summary>
/// Swipe a notification row left to delete it, as on a phone: the row follows the cursor, a ring around the
/// trash icon fills over <see cref="Threshold"/> pixels, and releasing with the ring full deletes it.
/// </summary>
public static class SwipeToDelete
{
    public const double Threshold = 90;
    private const double StartSlop = 6;      // smaller moves are still a click
    private const double OverdragFactor = 0.3; // past the threshold the row resists

    public static bool IsStart(double dx, double dy) => dx <= -StartSlop && Math.Abs(dx) > Math.Abs(dy);

    /// <summary>Row offset (≤ 0) for a horizontal drag of <paramref name="dx"/> pixels.</summary>
    public static double Offset(double dx)
    {
        if (dx >= 0) return 0;
        var distance = -dx;
        return distance <= Threshold ? -distance : -(Threshold + (distance - Threshold) * OverdragFactor);
    }

    public static double Progress(double offset) => Math.Clamp(-offset / Threshold, 0, 1);

    public static bool ShouldDelete(double offset) => -offset >= Threshold;
}
