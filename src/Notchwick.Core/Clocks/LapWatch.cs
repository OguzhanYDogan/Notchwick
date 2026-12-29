using System.Text.Json.Serialization;

namespace Notchwick.Core.Clocks;

/// <summary>Counts up, with laps (the newest first). Kept by its start time, like <see cref="Countdown"/>.</summary>
public sealed class LapWatch
{
    private const int MaxLaps = 99;

    public DateTime? RunningSince { get; set; }
    /// <summary>What had run before the last start.</summary>
    public TimeSpan Before { get; set; }
    public List<TimeSpan> Laps { get; set; } = [];

    [JsonIgnore] public bool IsRunning => RunningSince != null;
    [JsonIgnore] public bool IsOn => IsRunning || Before > TimeSpan.Zero;

    public TimeSpan Elapsed(DateTime now) => Before + (RunningSince is { } since && now > since ? now - since : TimeSpan.Zero);

    public void Toggle(DateTime now)
    {
        if (IsRunning) (Before, RunningSince) = (Elapsed(now), null);
        else RunningSince = now;
    }

    public void Lap(DateTime now)
    {
        if (IsRunning && Laps.Count < MaxLaps) Laps.Insert(0, Elapsed(now) - Laps.Aggregate(TimeSpan.Zero, (a, b) => a + b));
    }

    public void Reset() { (RunningSince, Before) = (null, TimeSpan.Zero); Laps.Clear(); }
}
