using Notchwick.Core.Calendar;

namespace Notchwick.Tests;

public class EventReminderTests
{
    private static readonly DateOnly Day = new(2026, 12, 29);
    private static DateTime At(int h, int m, int s = 0) => Day.ToDateTime(new TimeOnly(h, m, s));
    private static CalendarEvent Event(int? remind = 15, bool told = false, bool again = false)
        => new(Guid.Empty, Day, new(21, 0), new(22, 0), "Tasarım incelemesi", null, remind, told, again);

    [Fact]
    public void Told_once_fifteen_minutes_before()
    {
        Assert.Null(EventReminder.Take(Event(), At(20, 44, 59)).Notice);
        var (e, notice) = EventReminder.Take(Event(), At(20, 45));
        Assert.Equal(new ReminderNotice(ReminderMoment.Ahead, 15), notice);
        Assert.Null(EventReminder.Take(e, At(20, 50)).Notice);
        Assert.Null(EventReminder.Next(e));
        Assert.Null(EventReminder.Take(e, At(21, 0)).Notice); // not asked for again
    }

    [Fact]
    public void Told_again_at_the_start_when_asked()
    {
        var e = Event(told: true, again: true);
        Assert.Equal(At(21, 0), EventReminder.Next(e));
        Assert.Null(EventReminder.Take(e, At(20, 59)).Notice);
        var (after, notice) = EventReminder.Take(e, At(21, 0));
        Assert.Equal(ReminderMoment.Starting, notice!.Moment);
        Assert.Null(EventReminder.Next(after));
    }

    [Theory]
    [InlineData(21, 0, ReminderMoment.Starting)]
    [InlineData(21, 20, ReminderMoment.Started)]
    public void Missed_while_asleep_but_still_going_on(int h, int m, ReminderMoment moment)
        => Assert.Equal(moment, EventReminder.Take(Event(), At(h, m)).Notice!.Moment);

    [Fact]
    public void What_is_over_is_not_told_and_not_looked_at_again()
    {
        var (e, notice) = EventReminder.Take(Event(again: true), At(22, 0));
        Assert.Null(notice);
        Assert.Null(EventReminder.Next(e));
    }

    [Fact]
    public void Late_but_before_the_start_it_tells_what_is_left()
        => Assert.Equal(new ReminderNotice(ReminderMoment.Ahead, 4), EventReminder.Take(Event(), At(20, 56, 30)).Notice);

    [Fact]
    public void Without_a_reminder_nothing_is_told()
    {
        Assert.Null(EventReminder.Next(Event(null)));
        Assert.Null(EventReminder.Take(Event(null), At(21, 0)).Notice);
    }

    [Fact]
    public void At_the_start_itself()
        => Assert.Equal(ReminderMoment.Starting, EventReminder.Take(Event(0), At(21, 0)).Notice!.Moment);

    [Fact]
    public void The_reminder_may_fall_on_the_day_before()
    {
        var e = Event(30) with { Start = new(0, 10) };
        Assert.Equal(Day.AddDays(-1).ToDateTime(new(23, 40)), EventReminder.Next(e));
    }

    [Fact]
    public void Written_when_its_moment_has_passed_it_is_told_only_at_the_start()
    {
        var e = EventReminder.Written(Event(), null, At(20, 50));
        Assert.Equal((true, true), (e.Told, e.Again));
        Assert.Equal(At(21, 0), EventReminder.Next(e));
        Assert.Null(EventReminder.Next(EventReminder.Written(Event(), null, At(21, 30)))); // already begun
        Assert.Equal(At(20, 45), EventReminder.Next(EventReminder.Written(Event(), null, At(12, 0))));
    }

    [Fact]
    public void Only_a_new_time_is_told_anew()
    {
        var told = Event(told: true, again: true);
        var renamed = EventReminder.Written(Event() with { Title = "Yeni ad" }, told, At(20, 50));
        Assert.Equal((true, true), (renamed.Told, renamed.Again));
        var moved = EventReminder.Written(Event() with { Start = new(21, 30) }, told, At(20, 50));
        Assert.Equal(At(21, 15), EventReminder.Next(moved));
    }

    [Fact]
    public void The_closed_notch_counts_to_the_first_that_was_told()
    {
        var first = Event(told: true);
        var later = Event(60, told: true) with { Start = new(21, 30) };
        Assert.Equal(first, EventReminder.Coming([later, first, Event(null)], At(20, 48)));
        Assert.Equal(later, EventReminder.Coming([later, first], At(21, 0)));
        Assert.Null(EventReminder.Coming([Event(), Event(null)], At(20, 30)));
        Assert.Equal(12, EventReminder.MinutesTo(first, At(20, 48)));
        Assert.Equal(1, EventReminder.MinutesTo(first, At(20, 59, 40)));
    }

    [Fact]
    public void Kept_in_the_file_and_older_files_still_open()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var store = new EventStore(folder);
            store.Save([Event(60, true, true)]);
            Assert.Equal(Event(60, true, true), Assert.Single(store.Load()));
            File.WriteAllText(Path.Combine(folder, "events.json"),
                """[{"Id":"00000000-0000-0000-0000-000000000000","Date":"2026-12-29","Start":"21:00:00","End":"22:00:00","Title":"Tasarım incelemesi","Color":null}]""");
            Assert.Equal(Event(null), Assert.Single(store.Load()));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Theory]
    [InlineData(null, null, "Yok")]
    [InlineData(0, "vaktinde", "Vaktinde")]
    [InlineData(15, "15 dk", "15 dk önce")]
    [InlineData(60, "1 sa", "1 sa önce")]
    public void Words(int? minutes, string? label, string longer)
    {
        Assert.Equal(label, EventReminder.Label(minutes));
        Assert.Equal(longer, EventReminder.Long(minutes));
        Assert.Equal(longer, EventReminder.Choices.Single(c => c.Minutes == minutes).Long);
    }
}
