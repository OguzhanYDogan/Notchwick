namespace Notchwick.Core.Drawer;

/// <summary>
/// Where each file lies on the progress ring (0–1, clockwise from the top): by size, but never too short to see.
/// The ring has no gaps, so a position never skips from one file to the next.
/// </summary>
public sealed class RingLayout
{
    public const int MaxMarks = 12;
    private const double SmallestShare = 0.07;

    private readonly double[] _portions, _shares, _starts;

    public RingLayout(IReadOnlyList<long> sizes)
    {
        if (sizes.Count == 0) throw new ArgumentException("no files", nameof(sizes));
        double total = sizes.Sum(s => Math.Max(1, s));
        _portions = sizes.Select(s => Math.Max(1, s) / total).ToArray();
        var least = Math.Min(SmallestShare, 1.0 / sizes.Count);
        var sum = _portions.Sum(p => Math.Max(p, least));
        _shares = _portions.Select(p => Math.Max(p, least) / sum).ToArray();
        _starts = new double[_shares.Length];
        for (var i = 1; i < _starts.Length; i++) _starts[i] = _starts[i - 1] + _shares[i - 1];
    }

    /// <summary>Where the files begin; none for a single file, or when there are too many to tell apart.</summary>
    public IReadOnlyList<double> Marks => _starts.Length is > 1 and <= MaxMarks ? _starts : [];

    /// <summary>The place on the ring for a share of all bytes.</summary>
    public double Position(double done)
    {
        var i = FileAt(done, out var before);
        return i == _starts.Length - 1 && done >= 1 ? 1 : _starts[i] + _shares[i] * Math.Clamp((done - before) / _portions[i], 0, 1);
    }

    /// <summary>The file a share of all bytes falls into.</summary>
    public int FileAt(double done) => FileAt(done, out _);

    private int FileAt(double done, out double before)
    {
        before = 0;
        var i = 0;
        while (i < _portions.Length - 1 && done >= before + _portions[i]) before += _portions[i++];
        return i;
    }
}
