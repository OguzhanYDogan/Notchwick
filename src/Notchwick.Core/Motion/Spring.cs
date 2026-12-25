namespace Notchwick.Core.Motion;

/// <summary>
/// A damped spring for one animated number. The target can change at any time, also halfway: position and speed
/// carry on from where they are, so a movement that is redirected never jumps.
/// </summary>
public sealed class Spring(double stiffness, double damping)
{
    private const double MaxStep = 1 / 240.0, MaxFrame = 1 / 20.0, RestDistance = 0.02, RestSpeed = 0.5;

    public double Value { get; private set; }
    public double Velocity { get; private set; }
    public double Target { get; set; }

    public bool IsMoving => Value != Target || Velocity != 0;

    /// <summary>Goes to the value at once, without movement.</summary>
    public void Snap(double value)
    {
        Value = Target = value;
        Velocity = 0;
    }

    /// <summary>Advances by the time since the last frame; false once it has come to rest on the target.</summary>
    public bool Step(double seconds)
    {
        // A long pause (the app was busy) counts as one slow frame. Small steps keep a stiff spring stable.
        var left = Math.Clamp(seconds, 0, MaxFrame);
        while (left > 0)
        {
            var dt = Math.Min(left, MaxStep);
            Velocity += ((Target - Value) * stiffness - Velocity * damping) * dt;
            Value += Velocity * dt;
            left -= dt;
        }
        if (Math.Abs(Target - Value) < RestDistance && Math.Abs(Velocity) < RestSpeed) Snap(Target);
        return IsMoving;
    }
}
