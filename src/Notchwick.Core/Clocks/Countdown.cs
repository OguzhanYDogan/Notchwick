namespace Notchwick.Core.Clocks;

/// <summary>
/// A countdown kept by its end time, not by counting: it stays right while the computer sleeps and after a restart.
/// Paused, it keeps the time left instead. All times are UTC.
/// </summary>
public sealed class Countdown
{
    public string Name { get; set; } = "";
    /// <summary>What the ring counts as full; grows when time is added beyond it.</summary>
    public TimeSpan Total { get; set; }
    /// <summary>Set while it runs.</summary>
    public DateTime? EndsAt { get; set; }
    /// <summary>The time left while it is paused.</summary>
    public TimeSpan Held { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public bool IsRunning => EndsAt != null;
    [System.Text.Json.Serialization.JsonIgnore] public bool IsOn => EndsAt != null || Held > TimeSpan.Zero;

    public TimeSpan Left(DateTime now)
    {
        var left = EndsAt is { } end ? end - now : Held;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>The share left, 1 to 0.</summary>
    public double Share(DateTime now) => Total > TimeSpan.Zero ? Math.Clamp(Left(now) / Total, 0, 1) : 0;

    /// <summary>How long ago it ended; null while it has not.</summary>
    public TimeSpan? Late(DateTime now) => EndsAt is { } end && end <= now ? now - end : null;

    public void Start(DateTime now, TimeSpan total, string name = "") => (Name, Total, EndsAt, Held) = (name, total, now + total, TimeSpan.Zero);

    /// <summary>Set to a length, waiting to be started with <see cref="Toggle"/>.</summary>
    public void Hold(TimeSpan total) => (Total, EndsAt, Held) = (total, null, total);

    public void Toggle(DateTime now)
    {
        if (IsRunning) (Held, EndsAt) = (Left(now), null);
        else if (IsOn) (EndsAt, Held) = (now + Held, TimeSpan.Zero);
    }

    public void Add(DateTime now, TimeSpan more)
    {
        if (!IsOn) return;
        if (IsRunning) EndsAt += more; else Held += more;
        if (Left(now) > Total) Total = Left(now);
    }

    public void Stop() => (EndsAt, Held) = (null, TimeSpan.Zero);
}
