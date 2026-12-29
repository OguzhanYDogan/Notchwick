using System.Text.Json.Serialization;

namespace Notchwick.Core.Clocks;

public enum PomodoroTurn { BreakStarted, FocusWaits, RoundDone }

/// <summary>
/// Four times focus, each followed by a break, the last one long. A break starts by itself; going back to work waits
/// for a word from the user.
/// </summary>
public sealed class Pomodoro
{
    public const int StepCount = 8;
    public static readonly TimeSpan Snooze = TimeSpan.FromMinutes(5);

    public int Focus { get; set; } = 25;
    public int ShortBreak { get; set; } = 5;
    public int LongBreak { get; set; } = 15;
    public int Step { get; set; }
    public Countdown Clock { get; set; } = new();

    [JsonIgnore] public bool IsOn => Clock.IsOn;
    [JsonIgnore] public bool IsBreak => Step % 2 == 1;
    /// <summary>The step has not begun: it waits for the user.</summary>
    [JsonIgnore] public bool IsWaiting => IsOn && !Clock.IsRunning && Clock.Held == Clock.Total;

    public int Minutes(int step) => step == StepCount - 1 ? LongBreak : step % 2 == 1 ? ShortBreak : Focus;
    public static string NameOf(int step) => step == StepCount - 1 ? "Uzun mola" : step % 2 == 1 ? "Mola" : "Odak";

    public void Start(DateTime now) { Step = 0; Begin(now); }

    private void Begin(DateTime now) => Clock.Start(now, TimeSpan.FromMinutes(Minutes(Step)));

    public void Stop() { Clock.Stop(); Step = 0; }

    /// <summary>On to the next step, running or paused as before.</summary>
    public void Skip(DateTime now)
    {
        if (!IsOn) return;
        var run = Clock.IsRunning;
        Step = (Step + 1) % StepCount;
        if (run) Begin(now); else Clock.Hold(TimeSpan.FromMinutes(Minutes(Step)));
    }

    /// <summary>The time of this step is up.</summary>
    public PomodoroTurn Finish(DateTime now)
    {
        if (Step >= StepCount - 1) { Stop(); return PomodoroTurn.RoundDone; }
        Step++;
        if (IsBreak) { Begin(now); return PomodoroTurn.BreakStarted; }
        Clock.Hold(TimeSpan.FromMinutes(Minutes(Step)));
        return PomodoroTurn.FocusWaits;
    }

    /// <summary>Instead of going back to work: five more minutes of the break.</summary>
    public void ExtendBreak(DateTime now)
    {
        if (!IsOn || IsBreak || Step == 0) return;
        Step--;
        Clock.Start(now, Snooze);
    }

    /// <summary>The share of the whole round that is done, 0 to 1.</summary>
    public double Progress(DateTime now)
    {
        if (!IsOn) return 0;
        double all = Enumerable.Range(0, StepCount).Sum(Minutes), before = Enumerable.Range(0, Step).Sum(Minutes);
        return Math.Clamp((before + Minutes(Step) * (1 - Clock.Share(now))) / all, 0, 1);
    }

    /// <summary>Where each step lies on the ring, 0 to 1, with a gap between them.</summary>
    public IReadOnlyList<(double From, double To)> Segments()
    {
        const double gap = 0.021;
        double all = Enumerable.Range(0, StepCount).Sum(Minutes), at = 0;
        return Enumerable.Range(0, StepCount).Select(i =>
        {
            var (from, to) = (at, at += Minutes(i) / all);
            // A very short step next to long ones still gets a dot.
            var cut = Math.Min(gap, (to - from) / 2);
            return (from + cut, to - cut);
        }).ToList();
    }

    public void ChangeFocus(int dir) => Focus = Math.Clamp(Focus + 5 * dir, 5, 90);
    public void ChangeShortBreak(int dir) => ShortBreak = Math.Clamp(ShortBreak + dir, 1, 60);
    public void ChangeLongBreak(int dir) => LongBreak = Math.Clamp(LongBreak + 5 * dir, 5, 60);
}
