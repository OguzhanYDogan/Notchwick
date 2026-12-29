namespace Notchwick.Core.Clocks;

/// <summary>
/// The shape of a list row whose right end is rolled up like a carpet. The sheet leaves the floor and winds round
/// itself; it is cut into slices, each at a place, a height above the floor and an angle, and as wide as the row is there.
/// </summary>
public sealed class RolledSheet
{
    /// <param name="X">From the left end of the row.</param>
    /// <param name="Z">Above the floor.</param>
    /// <param name="Angle">How far the sheet has turned, in radians.</param>
    /// <param name="Height">The row's height at this place (its ends are round).</param>
    public readonly record struct Slice(double X, double Z, double Angle, double Height);

    private const double RowHeight = 38, Thickness = 1.9;

    /// <summary>Lifted a hair, opened far enough for the bin.</summary>
    public const double Hint = 14, Open = 65;

    public IReadOnlyList<Slice> Slices { get; }
    /// <summary>Where the sheet leaves the floor.</summary>
    public double Fold { get; }
    /// <summary>0: merely lifted, blends into the row. 1: a real roll.</summary>
    public double Bigness { get; }
    /// <summary>Over this length after the fold the row fades into the sheet.</summary>
    public double Blend { get; }
    public double Radius { get; }
    public double Turned => Slices[^1].Angle;

    /// <param name="length">How much of the row is off the floor.</param>
    /// <param name="deleted">The whole row is being rolled up: it does not run thin at its other end.</param>
    public RolledSheet(double width, double length, bool deleted)
    {
        length = Math.Clamp(length, 0, width);
        Fold = width - length;
        Bigness = Smooth(16, 38, length);
        Blend = Math.Min(length * 0.6, 8) * (1 - Bigness);
        Radius = 21 + (Math.Max(7.2, Math.Sqrt(7 + length * 0.72)) - 21) * Smooth(14, 44, length);

        var slices = new List<Slice>();
        double angle = 0, at = 0;
        while (true)
        {
            var radius = Math.Max(1.6, Radius - Thickness * angle / Math.Tau);
            var height = HeightAt(length - at, width);
            if (deleted) height = Math.Max(height, at > RowHeight / 2 ? 30 : 0);
            slices.Add(new Slice(Fold + radius * Math.Sin(angle), Radius - radius * Math.Cos(angle), angle, height));
            if (at >= length) break;
            var step = Math.Min(length > 100 ? 1.2 : 0.7, length - at);
            at += step;
            angle += step / radius;
        }
        Slices = slices;
    }

    private static double HeightAt(double fromEnd, double width)
    {
        const double r = RowHeight / 2;
        var d = Math.Min(fromEnd, width - fromEnd);
        return d >= r ? RowHeight : d <= 0 ? 0 : 2 * Math.Sqrt(r * r - (r - d) * (r - d));
    }

    public static double Smooth(double from, double to, double x)
    {
        x = Math.Clamp((x - from) / (to - from), 0, 1);
        return x * x * (3 - 2 * x);
    }
}
