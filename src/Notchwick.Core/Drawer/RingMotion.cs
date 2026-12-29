using Notchwick.Core.Motion;

namespace Notchwick.Core.Drawer;

/// <summary>
/// Moves the progress ring. The network delivers in bursts; what is drawn follows through two damped springs, one for
/// the bytes and one for the place on the ring, so neither a burst nor the end of a file shows as a jump.
/// </summary>
public sealed class RingMotion(bool animate)
{
    private const double Scale = 1000; // Spring comes to rest at 0.02: far finer than a pixel this way
    private const double GrowDelay = 0.1, GrowTime = 0.75, MergeTime = 1.25, FillTime = 1.25;

    private readonly Spring _bytes = new(34, 11.7), _place = new(70, 16.8);
    private double _time, _sinceMerge = double.MaxValue;
    private int _file = -1;

    /// <summary>The share of all bytes to write as a percentage.</summary>
    public double Shown => Math.Clamp(_bytes.Value / Scale, 0, 1);
    /// <summary>Where the bead is on the ring (0–1).</summary>
    public double Place => Math.Clamp(_place.Value / Scale, 0, 1);
    /// <summary>How stretched the bead is by its speed (0–1).</summary>
    public double Stretch { get; private set; }
    /// <summary>How far the glass in the middle reaches out to the bead (0–1): once after each file.</summary>
    public double Merge { get; private set; }
    /// <summary>How far the ring has opened (0–1).</summary>
    public double Grown { get; private set; } = animate ? 0 : 1;
    /// <summary>The end: the bead sinks into the middle and its colour spreads (0–1).</summary>
    public double Fill { get; private set; }
    /// <summary>The file the bead is in, as an index into the layout.</summary>
    public int File => Math.Max(0, _file);
    /// <summary>The file before it, and how far its icon has given way (0–1).</summary>
    public int PreviousFile { get; private set; }
    public double IconFade { get; private set; } = 1;
    public bool IsComplete => Fill >= 1;

    /// <param name="done">The share of all bytes sent.</param>
    /// <param name="finished">Everything arrived: play the end once the bead is there.</param>
    public void Step(double seconds, RingLayout layout, double done, bool finished)
    {
        seconds = Math.Clamp(seconds, 0, 0.05);
        _time += seconds;
        if (animate) Grown = 1 - Math.Pow(1 - Math.Clamp((_time - GrowDelay) / GrowTime, 0, 1), 3);

        _bytes.Target = done * Scale;
        for (var left = seconds; left > 0; left -= 1 / 240.0)
        {
            var step = Math.Min(left, 1 / 240.0);
            _bytes.Step(step);
            _place.Target = layout.Position(Shown) * Scale;
            _place.Step(step);
        }

        var file = layout.FileAt(Shown);
        if (_file < 0) PreviousFile = _file = file;
        else if (file != _file)
        {
            if (file > _file) _sinceMerge = 0;
            (PreviousFile, _file, IconFade) = (_file, file, 0);
        }
        IconFade = Math.Min(1, IconFade + seconds * 3);

        _sinceMerge += seconds;
        var reach = animate && _sinceMerge < MergeTime ? Math.Pow(Math.Sin(Math.PI * _sinceMerge / MergeTime), 2) : 0;
        Merge += (reach - Merge) * Math.Min(1, seconds * 9);
        var stretch = animate ? Math.Min(1, Math.Abs(_place.Velocity / Scale) * 3.2) : 0;
        Stretch += (stretch - Stretch) * Math.Min(1, seconds * 7);

        if (finished && Shown > 0.998 && Place > 0.996) Fill = Math.Min(1, Fill + seconds / (animate ? FillTime : 0.2));
    }
}
