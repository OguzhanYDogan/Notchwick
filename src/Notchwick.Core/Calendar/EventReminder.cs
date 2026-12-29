namespace Notchwick.Core.Calendar;

public enum ReminderMoment
{
    /// <summary>It is still to come.</summary>
    Ahead,
    /// <summary>It starts now.</summary>
    Starting,
    /// <summary>It started a while ago (the computer was asleep) and is still going on.</summary>
    Started,
}

/// <param name="Minutes">Until the start, rounded up; 0 once it has started.</param>
public sealed record ReminderNotice(ReminderMoment Moment, int Minutes);

/// <summary>When an event is told. Times are the local time on the wall.</summary>
public static class EventReminder
{
    /// <summary>For a new event.</summary>
    public const int Default = 15;

    /// <summary>What can be chosen: minutes before the start, or null for none.</summary>
    public static IReadOnlyList<(int? Minutes, string Short, string Long)> Choices { get; } =
    [
        (null, "Yok", "Yok"),
        (0, "Tam", "Vaktinde"),
        (5, "5", "5 dk önce"),
        (15, "15", "15 dk önce"),
        (30, "30", "30 dk önce"),
        (60, "1 sa", "1 sa önce"),
    ];

    /// <summary>Beside the time in the list: "15 dk"; null without a reminder.</summary>
    public static string? Label(int? minutes) => minutes switch
    {
        null => null,
        0 => "vaktinde",
        >= 60 when minutes % 60 == 0 => $"{minutes / 60} sa",
        _ => $"{minutes} dk",
    };

    /// <summary>The same in the editor: "15 dk önce".</summary>
    public static string Long(int? minutes) => minutes is null or 0 ? minutes == 0 ? "Vaktinde" : "Yok" : $"{Label(minutes)} önce";

    private static DateTime Start(CalendarEvent e) => e.Date.ToDateTime(e.Start);
    private static DateTime Moment(CalendarEvent e) => Start(e).AddMinutes(-e.Remind ?? 0);

    /// <summary>When it has something to tell next; null when there is nothing more.</summary>
    public static DateTime? Next(CalendarEvent e)
        => e.Remind != null && !e.Told ? Moment(e) : e.Again ? Start(e) : null;

    /// <summary>
    /// The event as it is to be kept from now on, and what to tell of it now (null: it is not time yet, or it is over).
    /// </summary>
    public static (CalendarEvent Event, ReminderNotice? Notice) Take(CalendarEvent e, DateTime now)
    {
        if (Next(e) is not { } next || next > now) return (e, null);
        var start = Start(e);
        if (now < start) return (e with { Told = true }, new(ReminderMoment.Ahead, MinutesTo(e, now)));
        var kept = e with { Told = true, Again = false };
        if (now - start < TimeSpan.FromMinutes(1)) return (kept, new(ReminderMoment.Starting, 0));
        return (kept, now < e.Date.ToDateTime(e.End) ? new(ReminderMoment.Started, 0) : null);
    }

    /// <summary>
    /// An event as it was just written in the editor. A new time is told anew; if its moment has already passed, the
    /// one who wrote it knows, and it is told only when it starts.
    /// </summary>
    public static CalendarEvent Written(CalendarEvent e, CalendarEvent? before, DateTime now)
    {
        if (before != null && (before.Date, before.Start, before.Remind) == (e.Date, e.Start, e.Remind))
            return e with { Told = before.Told, Again = before.Again };
        var passed = e.Remind != null && Moment(e) <= now;
        return e with { Told = passed, Again = passed && now < Start(e) };
    }

    public static int MinutesTo(CalendarEvent e, DateTime now) => (int)Math.Ceiling((Start(e) - now).TotalMinutes);

    /// <summary>The event the closed notch counts down to: the first one that was told and has not started.</summary>
    public static CalendarEvent? Coming(IEnumerable<CalendarEvent> events, DateTime now)
        => events.Where(e => e.Remind > 0 && e.Told && Start(e) > now && Moment(e) <= now).OrderBy(Start).FirstOrDefault();
}
