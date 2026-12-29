using System.Text.Json;

namespace Notchwick.Core.Clocks;

/// <summary>Everything the time tab keeps.</summary>
public sealed class ClockState
{
    /// <summary>The length chosen on the ring.</summary>
    public int Minutes { get; set; } = 10;
    public int Seconds { get; set; }
    public Countdown Timer { get; set; } = new();
    public Pomodoro Pomodoro { get; set; } = new();
    public LapWatch Watch { get; set; } = new();
    public List<Alarm> Alarms { get; set; } = [];

    /// <summary>The switched-on alarm that sounds first.</summary>
    public Alarm? NextAlarm() => Alarms.Where(a => a.Due != null).MinBy(a => a.Due);

    public void SortAlarms() => Alarms.Sort((a, b) => (a.Hour * 60 + a.Minute).CompareTo(b.Hour * 60 + b.Minute));
}

/// <summary>The state in clocks.json, written atomically. A missing or broken file is a fresh start.</summary>
public sealed class ClockStore(string folder)
{
    private string JsonPath => Path.Combine(folder, "clocks.json");

    public ClockState Load()
    {
        try
        {
            var state = File.Exists(JsonPath) ? JsonSerializer.Deserialize<ClockState>(File.ReadAllText(JsonPath)) ?? new() : new();
            return Repair(state);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new();
        }
    }

    /// <summary>The file can be edited by hand: nothing in it may break the tab.</summary>
    private static ClockState Repair(ClockState s)
    {
        var dial = new TimerDial();
        dial.Set(s.Minutes, s.Seconds);
        (s.Minutes, s.Seconds) = (dial.Minutes, dial.Seconds);
        (s.Timer, s.Pomodoro, s.Watch, s.Alarms) = (s.Timer ?? new(), s.Pomodoro ?? new(), s.Watch ?? new(), s.Alarms ?? []);
        s.Timer.Name ??= "";
        s.Pomodoro.Clock ??= new();
        s.Pomodoro.Step = Math.Clamp(s.Pomodoro.Step, 0, Pomodoro.StepCount - 1);
        s.Pomodoro.Focus = Math.Clamp(s.Pomodoro.Focus, 5, 90);
        s.Pomodoro.ShortBreak = Math.Clamp(s.Pomodoro.ShortBreak, 1, 60);
        s.Pomodoro.LongBreak = Math.Clamp(s.Pomodoro.LongBreak, 5, 60);
        s.Watch.Laps ??= [];
        s.Alarms.RemoveAll(a => a is null || a.Hour is < 0 or > 23 || a.Minute is < 0 or > 59);
        foreach (var a in s.Alarms) { a.Name ??= ""; a.Days = (a.Days ?? []).Where(d => d is >= 0 and < 7).Distinct().Order().ToList(); }
        s.SortAlarms();
        return s;
    }

    public void Save(ClockState state)
    {
        Directory.CreateDirectory(folder);
        var tmp = JsonPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(state));
        File.Move(tmp, JsonPath, overwrite: true);
    }
}
