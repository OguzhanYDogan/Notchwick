using GlassNotch.Core.Calendar;
using Xunit;

namespace GlassNotch.Tests;

public class MonthGridTests
{
    [Fact]
    public void Weeks_start_on_monday_and_cover_the_month()
    {
        var days = MonthGrid.Days(2026, 10); // 1 Oct 2026 is a Thursday, 31 Oct a Saturday
        Assert.Equal(new DateOnly(2026, 9, 28), days[0]);
        Assert.Equal(new DateOnly(2026, 11, 1), days[^1]);
        Assert.Equal(35, days.Count);
        Assert.All(days.Where((_, i) => i % 7 == 0), d => Assert.Equal(DayOfWeek.Monday, d.DayOfWeek));
    }

    [Fact]
    public void Month_starting_on_monday_has_no_leading_days()
        => Assert.Equal(new DateOnly(2026, 6, 1), MonthGrid.Days(2026, 6)[0]);

    [Fact]
    public void Four_week_february_is_exactly_four_rows()
        => Assert.Equal(28, MonthGrid.Days(2027, 2).Count); // 1 Feb 2027 is a Monday
}

public class TimeInputTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("9", 9)]
    [InlineData("09", 9)]
    [InlineData(" 23 ", 23)]
    public void Hour_accepts_0_to_23(string text, int expected)
    {
        Assert.True(TimeInput.TryParseHour(text, out var h));
        Assert.Equal(expected, h);
    }

    [Theory]
    [InlineData("24")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("-1")]
    [InlineData("1a")]
    [InlineData("123")]
    public void Hour_rejects_the_rest(string? text) => Assert.False(TimeInput.TryParseHour(text, out _));

    [Theory]
    [InlineData("0", 0)]
    [InlineData("5", 5)]
    [InlineData("37", 37)]
    [InlineData("59", 59)]
    public void Minute_accepts_any_value_typed_by_hand(string text, int expected)
    {
        Assert.True(TimeInput.TryParseMinute(text, out var m));
        Assert.Equal(expected, m);
    }

    [Theory]
    [InlineData("60")]
    [InlineData("")]
    [InlineData("x")]
    public void Minute_rejects_the_rest(string text) => Assert.False(TimeInput.TryParseMinute(text, out _));

    [Theory]
    [InlineData(9, 1, 10)]
    [InlineData(9, -1, 8)]
    [InlineData(23, 1, 0)]  // wraps like a clock
    [InlineData(0, -1, 23)]
    public void Hour_arrows_step_by_one(int hour, int dir, int expected)
        => Assert.Equal(expected, TimeInput.StepHour(hour, dir));

    [Theory]
    [InlineData(0, 1, 10)]
    [InlineData(10, -1, 0)]
    [InlineData(37, 1, 40)]  // a hand-typed value snaps to the next ten that way
    [InlineData(37, -1, 30)]
    [InlineData(50, 1, 0)]   // wraps within the hour
    [InlineData(0, -1, 50)]
    [InlineData(55, 1, 0)]
    [InlineData(5, -1, 0)]
    public void Minute_arrows_step_by_ten(int minute, int dir, int expected)
        => Assert.Equal(expected, TimeInput.StepMinute(minute, dir));

    [Fact]
    public void Shows_two_digits() => Assert.Equal("05", TimeInput.TwoDigits(5));

    [Fact]
    public void Formats_as_hours_and_minutes() => Assert.Equal("09:05", TimeInput.Format(new TimeOnly(9, 5)));
}

public class EventRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public void Today_defaults_to_the_next_full_hour_for_an_hour()
        => Assert.Equal((new TimeOnly(15, 0), new TimeOnly(16, 0)),
                        EventRules.DefaultSlot(new DateTime(2026, 12, 11, 14, 20, 0), Today));

    [Fact]
    public void Late_evening_stays_on_the_same_day()
        => Assert.Equal((new TimeOnly(23, 0), new TimeOnly(23, 59)),
                        EventRules.DefaultSlot(new DateTime(2026, 12, 11, 23, 30, 0), Today));

    [Fact]
    public void Another_day_defaults_to_nine_to_ten()
        => Assert.Equal((new TimeOnly(9, 0), new TimeOnly(10, 0)),
                        EventRules.DefaultSlot(new DateTime(2026, 12, 11, 14, 20, 0), Today.AddDays(3)));

    [Theory]
    [InlineData("Koşu", 9, 0, 10, 0, true)]
    [InlineData("  ", 9, 0, 10, 0, false)]
    [InlineData(null, 9, 0, 10, 0, false)]
    [InlineData("Koşu", 10, 0, 10, 0, false)]
    [InlineData("Koşu", 11, 0, 10, 0, false)]
    public void Saving_needs_a_title_and_an_end_after_the_start(string? title, int sh, int sm, int eh, int em, bool expected)
        => Assert.Equal(expected, EventRules.CanSave(title, new TimeOnly(sh, sm), new TimeOnly(eh, em)));
}

public class DayRollTests
{
    [Fact]
    public void Rolls_through_every_day_in_between()
        => Assert.Equal([10, 11, 12, 13, 14], DayRoll.Steps(new DateOnly(2026, 10, 10), new DateOnly(2026, 10, 14)));

    [Fact]
    public void Rolls_backwards_too()
        => Assert.Equal([14, 13, 12], DayRoll.Steps(new DateOnly(2026, 10, 14), new DateOnly(2026, 10, 12)));

    [Fact]
    public void Crosses_the_month_end_in_date_order()
        => Assert.Equal([30, 31, 1, 2], DayRoll.Steps(new DateOnly(2026, 10, 30), new DateOnly(2026, 11, 2)));

    [Fact]
    public void Long_jumps_are_thinned_but_keep_both_ends()
    {
        var steps = DayRoll.Steps(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 28), max: 7);
        Assert.Equal(7, steps.Count);
        Assert.Equal(1, steps[0]);
        Assert.Equal(28, steps[^1]);
        Assert.Equal(steps.OrderBy(s => s), steps); // still in order
    }

    [Fact]
    public void Same_day_is_a_single_step()
        => Assert.Equal([10], DayRoll.Steps(new DateOnly(2026, 10, 10), new DateOnly(2026, 10, 10)));
}

public class EventStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-events-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Saved_events_load_back()
    {
        var store = new EventStore(_dir);
        var e = new CalendarEvent(Guid.NewGuid(), new DateOnly(2026, 10, 10), new TimeOnly(9, 0), new TimeOnly(11, 0), "Koşu");
        store.Save([e]);
        Assert.Equal([e], new EventStore(_dir).Load());
    }

    [Fact]
    public void Missing_file_is_an_empty_calendar() => Assert.Empty(new EventStore(_dir).Load());

    [Fact]
    public void Corrupt_file_is_an_empty_calendar()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "events.json"), "{ not json");
        Assert.Empty(new EventStore(_dir).Load());
    }

    [Fact]
    public void Day_lists_its_events_by_start_time()
    {
        var day = new DateOnly(2026, 10, 10);
        var late = new CalendarEvent(Guid.NewGuid(), day, new TimeOnly(12, 0), new TimeOnly(13, 0), "Ses kaydı");
        var early = new CalendarEvent(Guid.NewGuid(), day, new TimeOnly(9, 0), new TimeOnly(11, 0), "Koşu");
        var other = new CalendarEvent(Guid.NewGuid(), day.AddDays(1), new TimeOnly(8, 0), new TimeOnly(9, 0), "Başka gün");
        Assert.Equal([early, late], CalendarEvents.ForDay([late, other, early], day));
    }
}

public class EventColorsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-colors-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Palette_starts_with_the_accent_and_has_seven_vivid_colours()
    {
        Assert.Equal(EventColors.Accent, EventColors.Palette[0].Key);
        Assert.Null(EventColors.Palette[0].Hex); // the accent comes from Windows
        Assert.Equal(8, EventColors.Palette.Count);
        Assert.All(EventColors.Palette.Skip(1), c => Assert.Matches("^#[0-9A-F]{6}$", c.Hex));
        Assert.Equal(EventColors.Palette.Count, EventColors.Palette.Select(c => c.Key).Distinct().Count());
    }

    [Theory]
    [InlineData("red", "#FF453A")]
    [InlineData("green", "#30D158")]
    public void Known_colour_resolves_to_its_hex(string key, string hex) => Assert.Equal(hex, EventColors.Hex(key));

    [Theory]
    [InlineData(null)]
    [InlineData("accent")]
    [InlineData("no-such-colour")]
    public void Accent_missing_or_unknown_means_the_accent(string? key) => Assert.Null(EventColors.Hex(key));

    [Fact]
    public void Events_saved_before_colours_existed_load_with_the_accent()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "events.json"),
            """[{"Id":"6f1c2c55-1d1e-4d38-9a49-3b9b6a0f2a11","Date":"2026-10-10","Start":"09:00:00","End":"11:00:00","Title":"Koşu"}]""");
        var e = Assert.Single(new EventStore(_dir).Load());
        Assert.Equal("Koşu", e.Title);
        Assert.Null(e.Color);
    }

    [Fact]
    public void Colour_is_saved_and_loaded()
    {
        var store = new EventStore(_dir);
        var e = new CalendarEvent(Guid.NewGuid(), new DateOnly(2026, 10, 10), new TimeOnly(9, 0), new TimeOnly(10, 0), "Koşu", "green");
        store.Save([e]);
        Assert.Equal("green", Assert.Single(new EventStore(_dir).Load()).Color);
    }
}
