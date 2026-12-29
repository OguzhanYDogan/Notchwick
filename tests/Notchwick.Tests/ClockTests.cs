using Notchwick.Core.Clocks;
using Notchwick.Core.Themes;
using Xunit;

namespace Notchwick.Tests;

public class CountdownTests
{
    private static readonly DateTime Now = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
    private static TimeSpan Min(double m) => TimeSpan.FromMinutes(m);

    [Fact]
    public void Counts_by_the_clock_and_tells_how_late_it_is()
    {
        var c = new Countdown();
        Assert.False(c.IsOn);
        c.Start(Now, Min(10), "Çay");
        Assert.Equal(Min(4), c.Left(Now + Min(6)));
        Assert.Equal(0.4, c.Share(Now + Min(6)), 6);
        Assert.Null(c.Late(Now + Min(9)));
        Assert.Equal(Min(3), c.Late(Now + Min(13)));
        Assert.Equal(TimeSpan.Zero, c.Left(Now + Min(13)));
    }

    [Fact]
    public void A_pause_keeps_the_time_left()
    {
        var c = new Countdown();
        c.Start(Now, Min(10));
        c.Toggle(Now + Min(2));
        Assert.False(c.IsRunning);
        Assert.True(c.IsOn);
        Assert.Null(c.Late(Now + Min(60)));
        c.Toggle(Now + Min(60));
        Assert.Equal(Min(8), c.Left(Now + Min(60)));
    }

    [Fact]
    public void Adding_time_never_overfills_the_ring()
    {
        var c = new Countdown();
        c.Add(Now, Min(5));
        Assert.False(c.IsOn);
        c.Start(Now, Min(10));
        c.Add(Now + Min(8), Min(1));
        Assert.Equal((Min(3), Min(10)), (c.Left(Now + Min(8)), c.Total));
        c.Add(Now + Min(8), Min(20));
        Assert.Equal(1, c.Share(Now + Min(8)));
        c.Stop();
        Assert.False(c.IsOn);
    }
}

public class PomodoroTests
{
    private static readonly DateTime Now = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_round_is_four_times_focus_with_a_long_break_at_the_end()
    {
        var p = new Pomodoro();
        p.Start(Now);
        var turns = new List<PomodoroTurn>();
        var minutes = new List<double>();
        for (var i = 0; i < 20 && p.IsOn; i++)
        {
            minutes.Add(p.Clock.Total.TotalMinutes);
            Assert.True(p.Clock.IsRunning);
            turns.Add(p.Finish(Now));
            if (turns[^1] == PomodoroTurn.FocusWaits) { Assert.True(p.IsWaiting); p.Clock.Toggle(Now); Assert.False(p.IsWaiting); }
        }
        Assert.Equal([25, 5, 25, 5, 25, 5, 25, 15], minutes);
        Assert.Equal(4, turns.Count(t => t == PomodoroTurn.BreakStarted));
        Assert.Equal(PomodoroTurn.RoundDone, turns[^1]);
    }

    [Fact]
    public void The_break_can_be_made_longer_instead_of_going_back()
    {
        var p = new Pomodoro();
        p.Start(Now);
        p.Finish(Now);
        p.Finish(Now);
        p.ExtendBreak(Now);
        Assert.True(p.IsBreak && p.Clock.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(5), p.Clock.Left(Now));
        Assert.Equal(PomodoroTurn.FocusWaits, p.Finish(Now));
        Assert.Equal(2, p.Step);
    }

    [Fact]
    public void Skipping_keeps_a_pause_paused()
    {
        var p = new Pomodoro();
        p.Start(Now);
        p.Skip(Now);
        Assert.True(p.IsBreak && p.Clock.IsRunning);
        p.Clock.Toggle(Now.AddMinutes(1));
        p.Skip(Now.AddMinutes(1));
        Assert.True(p.IsWaiting);
        Assert.False(p.IsBreak);
    }

    [Fact]
    public void Progress_and_segments_cover_the_whole_round()
    {
        var p = new Pomodoro();
        Assert.Equal(0, p.Progress(Now));
        p.Start(Now);
        Assert.Equal(12.5 / 130, p.Progress(Now.AddMinutes(12.5)), 6);
        p.Step = 7;
        Assert.Equal(1, p.Progress(Now.AddMinutes(25)), 6);
        p.ShortBreak = 1; p.Focus = 90;
        var s = p.Segments();
        Assert.Equal(8, s.Count);
        Assert.All(s, x => Assert.True(x.To >= x.From - 1e-9));
        Assert.All(s.Zip(s.Skip(1)), x => Assert.True(x.Second.From > x.First.To));
    }

    [Fact]
    public void Lengths_stay_within_their_limits()
    {
        var p = new Pomodoro();
        for (var i = 0; i < 100; i++) { p.ChangeFocus(1); p.ChangeShortBreak(-1); p.ChangeLongBreak(-1); }
        Assert.Equal((90, 1, 5), (p.Focus, p.ShortBreak, p.LongBreak));
    }
}

public class LapWatchTests
{
    [Fact]
    public void Laps_are_the_time_since_the_last_one()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var w = new LapWatch();
        w.Lap(now);
        Assert.Empty(w.Laps);
        w.Toggle(now);
        w.Lap(now.AddSeconds(10));
        w.Toggle(now.AddSeconds(15));
        Assert.Equal(15, w.Elapsed(now.AddSeconds(99)).TotalSeconds);
        w.Toggle(now.AddSeconds(100));
        w.Lap(now.AddSeconds(103));
        Assert.Equal([8, 10], w.Laps.Select(l => l.TotalSeconds));
        w.Reset();
        Assert.False(w.IsOn);
    }
}

public class AlarmTests
{
    private static readonly DateTime Tuesday = new(2026, 12, 29, 10, 0, 0);
    private static Alarm At(int h, int m, params int[] days) => new() { Hour = h, Minute = m, Days = [.. days] };

    [Fact]
    public void Next_time_follows_the_hour_and_the_days()
    {
        Assert.Equal(new DateTime(2026, 12, 29, 10, 1, 0), At(10, 1).Next(Tuesday));
        Assert.Equal(new DateTime(2026, 12, 30, 10, 0, 0), At(10, 0).Next(Tuesday)); // now is not next
        Assert.Equal(new DateTime(2027, 1, 4, 9, 0, 0), At(9, 0, 0).Next(Tuesday));
        Assert.Equal(new DateTime(2027, 1, 5, 9, 0, 0), At(9, 0, 1).Next(Tuesday)); // today's has passed: a week on
    }

    [Fact]
    public void One_without_days_rings_once_and_turns_off()
    {
        var a = At(10, 5);
        a.Switch(true, Tuesday);
        Assert.Null(a.TakeDue(Tuesday.AddMinutes(4)));
        Assert.Equal(TimeSpan.Zero, a.TakeDue(Tuesday.AddMinutes(5)));
        Assert.False(a.IsOn);
        Assert.Null(a.TakeDue(Tuesday.AddDays(1).AddMinutes(5)));
    }

    [Fact]
    public void A_missed_one_is_told_once_with_how_late_it_is()
    {
        var a = At(10, 5, 0, 1, 2, 3, 4);
        a.Switch(true, Tuesday);
        Assert.Equal(TimeSpan.FromMinutes(2 * 24 * 60 - 5), a.TakeDue(Tuesday.AddDays(2)));
        Assert.True(a.IsOn);
        Assert.Equal(new DateTime(2026, 12, 31, 10, 5, 0), a.NextAt);
        Assert.Null(a.TakeDue(Tuesday.AddDays(2)));
    }

    [Fact]
    public void Put_off_it_rings_again_even_when_it_was_for_once()
    {
        var a = At(10, 5);
        a.Switch(true, Tuesday);
        a.TakeDue(Tuesday.AddMinutes(5));
        a.Snooze(Tuesday.AddMinutes(6), TimeSpan.FromMinutes(5));
        Assert.False(a.IsOn);
        Assert.Null(a.TakeDue(Tuesday.AddMinutes(10)));
        Assert.NotNull(a.TakeDue(Tuesday.AddMinutes(11)));
        Assert.Null(a.Due);
    }

    [Fact]
    public void A_snooze_does_not_skip_the_next_regular_time()
    {
        var a = At(10, 5, 0, 1, 2, 3, 4, 5, 6);
        a.Switch(true, Tuesday);
        a.TakeDue(Tuesday.AddMinutes(5));
        var next = a.NextAt;
        a.Snooze(Tuesday.AddMinutes(5), TimeSpan.FromMinutes(5));
        a.TakeDue(Tuesday.AddMinutes(10));
        Assert.Equal((next, true), (a.NextAt, a.IsOn));
        a.Snooze(Tuesday, TimeSpan.FromMinutes(5));
        a.Switch(false, Tuesday);
        Assert.Null(a.Due);
    }

    [Fact]
    public void A_clock_that_was_wrong_does_not_put_it_off_for_weeks()
    {
        var a = At(10, 5);
        a.Switch(true, Tuesday.AddYears(1));
        Assert.Null(a.TakeDue(Tuesday));
        Assert.Equal(Tuesday.AddMinutes(5), a.NextAt);
    }

    [Theory]
    [InlineData("9:30", 9, 30)]
    [InlineData(" 09.30 ", 9, 30)]
    [InlineData("0705", 7, 5)]
    [InlineData("23:59", 23, 59)]
    public void Reads_a_time(string text, int hour, int minute)
    {
        Assert.True(AlarmText.TryParse(text, out var h, out var m));
        Assert.Equal((hour, minute), (h, m));
    }

    [Theory]
    [InlineData("24:00")]
    [InlineData("9:60")]
    [InlineData("9")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("ab:cd")]
    public void Refuses_what_is_no_time(string? text) => Assert.False(AlarmText.TryParse(text, out _, out _));

    [Fact]
    public void Texts()
    {
        Assert.Equal("bir kez", AlarmText.Days([]));
        Assert.Equal("hafta içi", AlarmText.Days([4, 3, 2, 1, 0]));
        Assert.Equal("hafta sonu", AlarmText.Days([5, 6]));
        Assert.Equal("Pt Ça", AlarmText.Days([2, 0]));
        Assert.Equal("her gün", AlarmText.Days([0, 1, 2, 3, 4, 5, 6]));
        Assert.Equal("birazdan", AlarmText.In(TimeSpan.FromSeconds(20)));
        Assert.Equal("5 dk sonra", AlarmText.In(TimeSpan.FromMinutes(5)));
        Assert.Equal("2 sa sonra", AlarmText.In(TimeSpan.FromHours(2)));
        Assert.Equal("2 sa 5 dk sonra", AlarmText.In(TimeSpan.FromMinutes(125)));
        Assert.Equal("3 gün sonra", AlarmText.In(TimeSpan.FromHours(80)));
        Assert.Equal("5:00", ClockText.Left(TimeSpan.FromSeconds(299.2)));
        Assert.Equal("1:00:01", ClockText.Left(TimeSpan.FromSeconds(3601)));
        Assert.Equal("0:00", ClockText.Left(TimeSpan.Zero));
        Assert.Equal("1:04,3", ClockText.Tenths(TimeSpan.FromSeconds(64.39)));
    }
}

public class ClockStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "nw-clock-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    [Fact]
    public void Running_clocks_and_alarms_survive_a_restart()
    {
        var now = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
        var local = new DateTime(2026, 12, 29, 13, 0, 0, DateTimeKind.Local);
        var s = new ClockState { Minutes = 25 };
        s.Timer.Start(now, TimeSpan.FromMinutes(10), "Çay");
        s.Pomodoro.Start(now);
        s.Pomodoro.Finish(now);
        s.Watch.Toggle(now);
        s.Watch.Lap(now.AddSeconds(3));
        s.Alarms.Add(new Alarm { Hour = 18, Name = "Çıkış", Days = [0, 1] });
        s.Alarms[0].Switch(true, local);
        new ClockStore(_folder).Save(s);

        var r = new ClockStore(_folder).Load();
        Assert.Equal((25, "Çay", TimeSpan.FromMinutes(4)), (r.Minutes, r.Timer.Name, r.Timer.Left(now.AddMinutes(6))));
        Assert.True(r.Pomodoro.IsBreak && r.Pomodoro.Clock.IsRunning);
        Assert.Equal(7, r.Watch.Elapsed(now.AddSeconds(7)).TotalSeconds);
        Assert.Single(r.Watch.Laps);
        Assert.Equal(s.Alarms[0].NextAt, r.Alarms[0].NextAt);
        Assert.Equal(DateTimeKind.Unspecified, r.Alarms[0].NextAt!.Value.Kind);
        Assert.Same(r.Alarms[0], r.NextAlarm());
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("""{"Minutes":9999,"Timer":null,"Pomodoro":{"Step":44,"Focus":-3,"Clock":null},"Watch":{"Laps":null},"Alarms":[null,{"Hour":99},{"Hour":7,"Name":null,"Days":[9,1,1]}]}""")]
    public void A_damaged_file_does_no_harm(string json)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "clocks.json"), json);
        var s = new ClockStore(_folder).Load();
        Assert.InRange(s.Minutes, 1, 180);
        Assert.InRange(s.Pomodoro.Step, 0, 7);
        Assert.InRange(s.Pomodoro.Focus, 5, 90);
        Assert.False(s.Timer.IsOn);
        Assert.All(s.Alarms, a => { Assert.Equal([1], a.Days); Assert.Equal("", a.Name); });
    }
}

public class TimerDialTests
{
    private static (double X, double Y) At(double minute, double radius = 76) => TimerDial.PointAt(minute / 60, radius);
    private static TimerDial Dial(int minutes) { var d = new TimerDial(); d.Set(minutes, 0); return d; }

    [Fact]
    public void Only_the_bead_and_the_line_can_be_held()
    {
        var d = Dial(10);
        Assert.False(d.Press(0, 0));
        var inside = At(40, 36);
        Assert.False(d.Press(inside.X, inside.Y));
        Assert.Equal(10, d.Minutes);
        Assert.Equal(TimerDial.Part.Bead, d.PartAt(At(12).X, At(12).Y));
        Assert.Equal(TimerDial.Part.Line, d.PartAt(At(40, 84).X, At(40, 84).Y));
    }

    [Fact]
    public void Taking_the_bead_beside_its_middle_does_not_move_it()
    {
        var d = Dial(10);
        Assert.True(d.Press(At(12).X, At(12).Y));
        Assert.Equal(10, d.Minutes);
        d.Drag(At(17).X, At(17).Y);
        Assert.Equal(15, d.Minutes);
    }

    [Theory]
    [InlineData(10, 40, 40)]
    [InlineData(70, 40, 100)] // stays in the hour that was chosen
    [InlineData(20, 0, 60)]
    public void The_line_brings_the_bead_to_the_pointer(int minutes, double at, int expected)
    {
        var d = Dial(minutes);
        Assert.True(d.Press(At(at).X, At(at).Y));
        Assert.Equal(expected, d.Minutes);
    }

    [Fact]
    public void Turns_past_the_hour_and_stops_at_both_ends()
    {
        var d = Dial(50);
        d.Press(At(50).X, At(50).Y);
        for (var m = 50; m <= 75; m++) d.Drag(At(m).X, At(m).Y);
        Assert.Equal(75, d.Minutes);
        for (var m = 75; m <= 200; m++) d.Drag(At(m).X, At(m).Y);
        Assert.Equal(180, d.Minutes);
        for (var m = 200; m >= 170; m--) d.Drag(At(m).X, At(m).Y);
        Assert.Equal(170, d.Minutes); // back in step with the pointer
        d.Release();
        d.Drag(At(1).X, At(1).Y);
        Assert.Equal(170, d.Minutes);
    }

    [Fact]
    public void Near_the_centre_the_pointer_is_ignored()
    {
        var d = Dial(10);
        d.Press(At(10).X, At(10).Y);
        d.Drag(-3, 3);
        Assert.Equal(10, d.Minutes);
    }

    [Fact]
    public void The_inner_ring_sets_seconds_in_steps_of_five()
    {
        var d = Dial(10);
        var p = At(31, 52);
        Assert.Equal(TimerDial.Part.Seconds, d.PartAt(p.X, p.Y));
        Assert.True(d.Press(p.X, p.Y));
        Assert.Equal((10, 30), (d.Minutes, d.Seconds));
        for (var s = 31; s <= 64; s++) d.Drag(At(s, 52).X, At(s, 52).Y);
        Assert.Equal((10, 5), (d.Minutes, d.Seconds)); // round like a clock, without touching the minutes
        for (var s = 64; s >= 56; s--) d.Drag(At(s, 52).X, At(s, 52).Y);
        Assert.Equal((10, 55), (d.Minutes, d.Seconds));
        Assert.InRange(d.SecondPlace, 0, 1);
    }

    [Fact]
    public void The_time_is_never_nothing()
    {
        var d = Dial(1);
        d.SetMinutes(0);
        Assert.Equal((1, 0), (d.Minutes, d.Seconds));
        d.SetSeconds(45);
        d.SetMinutes(0);
        Assert.Equal((TimeSpan.FromSeconds(45), 0.0), (d.Time, d.Place));
        d.SetSeconds(60);
        Assert.Equal(TimeSpan.FromSeconds(5), d.Time);
        d.SetSeconds(-5);
        Assert.Equal(55, d.Seconds);
    }

    [Fact]
    public void A_length_in_words()
    {
        Assert.Equal("45 saniye", ClockText.Words(TimeSpan.FromSeconds(45)));
        Assert.Equal("10 dakika", ClockText.Words(TimeSpan.FromMinutes(10)));
        Assert.Equal("2 dakika 30 saniye", ClockText.Words(TimeSpan.FromSeconds(150)));
    }

    [Fact]
    public void An_hour_is_a_full_ring() => Assert.Equal((1, 1 / 60.0), (Dial(60).Place, Dial(61).Place));
}

public class RollingDigitsTests
{
    private static string Shown(RollingDigits r) => string.Concat(r.Slots.Select(s => s.Sign ?? s.View().First));
    private static List<char?> Passed(RollingDigits r, int slot)
    {
        var seen = new List<char?>();
        for (var i = 0; i < 500; i++)
        {
            var c = r.Slots.ElementAt(slot).View() is var v && v.Moved > 0.5 ? v.Second : v.First;
            if (seen.Count == 0 || seen[^1] != c) seen.Add(c);
            if (!r.Step(1 / 120.0)) break;
        }
        return seen;
    }

    [Fact]
    public void The_first_text_stands_still()
    {
        var r = new RollingDigits();
        r.Set("10:00", 600);
        Assert.False(r.IsMoving);
        Assert.Equal("10:00", Shown(r));
    }

    [Fact]
    public void Rolls_through_the_digits_in_between_both_ways()
    {
        var r = new RollingDigits();
        r.Set("12", 12);
        r.Set("15", 15);
        Assert.Equal(['2', '3', '4', '5'], Passed(r, 1));
        r.Set("13", 13);
        Assert.Equal(['5', '4', '3'], Passed(r, 1));
        Assert.Equal("13", Shown(r));
    }

    [Fact]
    public void Goes_over_the_edge_in_one_step()
    {
        var r = new RollingDigits();
        r.Set("9:00", 540);
        r.Set("8:59", 539);
        Assert.Equal(['0', '9'], Passed(r, 3));
        r.Finish();
        Assert.Equal("8:59", Shown(r));
    }

    [Fact]
    public void A_number_may_grow_and_shrink()
    {
        var r = new RollingDigits();
        r.Set("9:59", 599);
        r.Set("10:00", 600);
        r.Finish();
        Assert.Equal("10:00", Shown(r));
        r.Set("9:59", 599);
        r.Finish();
        Assert.Equal("9:59", Shown(r));
        r.Set("1:04,3", 64);
        Assert.False(r.IsMoving); // another shape: a fresh start
        r.Set("1:04,4", 64.1);
        Assert.False(r.IsMoving); // tenths do not roll
    }
}

public class RolledSheetTests
{
    [Fact]
    public void Flat_it_has_no_length()
    {
        var s = new RolledSheet(320, 0, false);
        Assert.Equal((320, 0.0, 0.0), (s.Fold, s.Turned, s.Bigness));
        Assert.Single(s.Slices);
    }

    [Fact]
    public void A_hint_only_lifts_the_end_a_little()
    {
        var s = new RolledSheet(320, RolledSheet.Hint, false);
        Assert.Equal(0, s.Bigness);
        Assert.InRange(s.Slices.Max(p => p.Z), 1, 6);
        Assert.True(s.Turned < 1);
    }

    [Fact]
    public void Open_it_is_a_roll_that_leaves_room_for_the_bin()
    {
        var s = new RolledSheet(320, RolledSheet.Open, false);
        Assert.Equal(1, s.Bigness);
        Assert.True(s.Turned > Math.Tau);
        Assert.True(s.Slices.Max(p => p.X) < 320 - 40); // the bin is 32 wide, 8 from the end
    }

    [Theory]
    [InlineData(30)]
    [InlineData(200)]
    [InlineData(320)]
    [InlineData(999)]
    public void Every_length_gives_finite_slices(double length)
    {
        var s = new RolledSheet(320, length, true);
        Assert.All(s.Slices, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Z) && p.Height is >= 0 and <= 38));
        Assert.InRange(s.Slices.Count, 2, 700);
    }
}

public class AccentClashTests
{
    [Theory]
    [InlineData("#FFC21A", true)]
    [InlineData("#E8343F", true)]
    [InlineData("#FF8C1A", true)]
    [InlineData("#00D5E1", false)]
    [InlineData("#4C9DFF", false)]
    [InlineData("#3FCB7C", false)]
    [InlineData("#808080", false)]
    public void Yellow_and_red_are_taken(string accent, bool expected) => Assert.Equal(expected, AccentClash.With(accent));
}

public class AlarmMelodyTests
{
    private static float[] Play(AlarmMelody m, double seconds) { var b = new float[(int)(seconds * 48000) * 2]; m.Read(b); return b; }
    private static double Loud(float[] b, double from, double to)
    {
        var part = b.AsSpan((int)(from * 48000) * 2, (int)((to - from) * 48000) * 2).ToArray();
        return Math.Sqrt(part.Average(x => (double)x * x));
    }

    [Theory]
    [InlineData("kalimba")]
    [InlineData("dawn")]
    [InlineData("drops")]
    public void Starts_quietly_grows_and_never_clips(string key)
    {
        var b = Play(new AlarmMelody(AlarmSound.Find(key), loop: true), 24);
        Assert.InRange(b.Max(Math.Abs), 0.2f, 0.9f);
        Assert.True(Loud(b, 18, 24) > 2 * Loud(b, 0, 2));
        Assert.True(Math.Abs(b[0]) < 0.001);
    }

    [Fact]
    public void Drops_are_the_default() => Assert.Equal("drops", AlarmSound.Find(null).Key);

    [Fact]
    public void Stopping_fades_without_a_click()
    {
        var m = new AlarmMelody(AlarmSound.All[0], loop: true);
        Play(m, 10);
        m.Stop();
        var b = Play(m, 0.7);
        Assert.True(m.IsOver);
        Assert.True(Loud(b, 0.5, 0.7) < 0.001);
        for (var i = 2; i < b.Length; i += 2) Assert.True(Math.Abs(b[i] - b[i - 2]) < 0.2);
    }

    [Fact]
    public void A_single_phrase_ends_by_itself()
    {
        var m = new AlarmMelody(AlarmSound.Find("unknown"), loop: false);
        var b = Play(m, 5);
        Assert.True(m.IsOver);
        Assert.True(Loud(b, 4.5, 5) < 0.003);
    }

    [Fact]
    public void Is_computed_far_faster_than_it_plays()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Play(new AlarmMelody(AlarmSound.All[0], loop: true), 20);
        Assert.True(clock.Elapsed.TotalSeconds < 10);
    }
}
