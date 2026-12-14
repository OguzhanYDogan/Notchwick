namespace GlassNotch.Core.Media;

/// <summary>
/// Speed of the media tab's record (0 still, 1 full): it eases up over 1.6 s when playback starts and down over
/// 1.4 s when it stops. A new ramp starts from wherever the speed is, so changing direction mid-ramp is smooth.
/// </summary>
public sealed class VinylSpin
{
    public static readonly TimeSpan SpinUp = TimeSpan.FromSeconds(1.6), SpinDown = TimeSpan.FromSeconds(1.4);
    /// <summary>One turn every 6 s at full speed: calmer than a real 33⅓ rpm record.</summary>
    public const double SecondsPerTurn = 6;

    private double _from, _to;
    private TimeSpan _start, _duration = TimeSpan.FromTicks(1);

    public void RampTo(double target, TimeSpan now)
    {
        _from = Speed(now);
        _to = target;
        _start = now;
        _duration = target > _from ? SpinUp : SpinDown;
    }

    public double Speed(TimeSpan now)
    {
        var p = Math.Clamp((now - _start) / _duration, 0, 1);
        return _from + (_to - _from) * EaseInOut(p);
    }

    public bool IsMoving(TimeSpan now) => _to > 0 || Speed(now) > 0;

    /// <summary>When the record will be still after a stop ramp; null while it is spinning or spinning up.</summary>
    public TimeSpan? StopsAt => _to == 0 && _from > 0 ? _start + _duration : null;

    public static double Advance(double angle, double speed, double seconds)
        => (angle + speed * 360 / SecondsPerTurn * seconds) % 360;

    private static double EaseInOut(double x) => x < 0.5 ? 2 * x * x : 1 - Math.Pow(-2 * x + 2, 2) / 2;
}
