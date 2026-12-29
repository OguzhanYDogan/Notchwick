namespace Notchwick.Core.Clocks;

/// <summary>
/// Setting a time by turning two rings: minutes on the outer one (a turn is an hour), seconds in steps of five on the
/// thin one inside it. Only the rings can be taken hold of; the middle does nothing. Positions are measured from the centre.
/// </summary>
public sealed class TimerDial
{
    public const int Max = 180, SecondStep = 5;
    public const double Radius = 76, SecondRadius = 52;
    private const double BeadReach = 20, LineReach = 13, DeadCentre = 22, SecondFrom = 42, SecondTo = 63;

    public enum Part { None, Bead, Line, Seconds }

    private double _raw, _last;
    private Part _held;

    public int Minutes { get; private set; } = 10;
    public int Seconds { get; private set; }
    public TimeSpan Time => new(0, Minutes, Seconds);
    public bool IsHeld => _held != Part.None;

    /// <summary>Where the bead belongs, 0 to 1; follows the pointer between the minutes while held. An hour is a full ring.</summary>
    public double Place => Turn(_held is Part.Bead or Part.Line ? Math.Clamp(_raw, 0, Max) : Minutes);

    /// <summary>The same for the seconds.</summary>
    public double SecondPlace => _held == Part.Seconds ? (_raw / 60 % 1 + 1) % 1 : Seconds / 60.0;

    private static double Turn(double minutes) => minutes <= 0 ? 0 : ((minutes - 1) % 60 + 1) / 60;

    public static (double X, double Y) PointAt(double place, double radius = Radius) =>
        (Math.Sin(place * Math.Tau) * radius, -Math.Cos(place * Math.Tau) * radius);

    private static double PlaceOf(double x, double y) => (Math.Atan2(x, -y) / Math.Tau + 1) % 1;

    public void Set(int minutes, int seconds)
    {
        Seconds = Math.Clamp(seconds, 0, 59) / SecondStep * SecondStep;
        SetMinutes(minutes);
    }

    // Never nothing at all: without seconds a minute is the least, without minutes five seconds.
    public void SetMinutes(int minutes) => Minutes = Math.Clamp(minutes, Seconds > 0 ? 0 : 1, Max);

    /// <summary>Goes round like a clock: after 55 comes 0. The minutes stay as they are.</summary>
    public void SetSeconds(int seconds)
    {
        Seconds = (seconds % 60 + 60) % 60 / SecondStep * SecondStep;
        if (Seconds == 0 && Minutes == 0) Seconds = SecondStep;
    }

    public Part PartAt(double x, double y)
    {
        var radius = Math.Sqrt(x * x + y * y);
        if (radius < SecondTo) return radius >= SecondFrom ? Part.Seconds : Part.None;
        var (bx, by) = PointAt(Turn(Minutes));
        if (Math.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by)) <= BeadReach) return Part.Bead;
        return Math.Abs(radius - Radius) <= LineReach ? Part.Line : Part.None;
    }

    /// <summary>Takes hold of a ring; false where there is nothing to hold.</summary>
    public bool Press(double x, double y)
    {
        _held = PartAt(x, y);
        if (_held == Part.None) return false;
        _last = PlaceOf(x, y);
        _raw = Minutes;
        if (_held == Part.Line) // the bead comes to the pointer, within the hour already chosen
        {
            var minute = _last * 60;
            Follow(Math.Max(0, Minutes - 1) / 60 * 60 + (minute < 0.5 ? 60 : minute));
        }
        else if (_held == Part.Seconds) Follow(_last * 60);
        return true;
    }

    public void Drag(double x, double y)
    {
        if (!IsHeld || Math.Sqrt(x * x + y * y) < DeadCentre) return; // so close to the centre a hair is half a turn
        var place = PlaceOf(x, y);
        var step = place - _last;
        if (step > 0.5) step--;
        if (step < -0.5) step++;
        _last = place;
        // Not limited: turned past an end and back, the bead meets the pointer where it left it.
        Follow(_raw + step * 60);
    }

    public void Release() => _held = Part.None;

    private void Follow(double raw)
    {
        _raw = raw;
        if (_held == Part.Seconds) SetSeconds((int)Math.Round(raw / SecondStep, MidpointRounding.AwayFromZero) * SecondStep);
        else SetMinutes((int)Math.Round(raw, MidpointRounding.AwayFromZero));
    }
}
