using System.Globalization;
using System.Text.Json;

namespace Notchwick.Core.Calendar;

/// <param name="Color">A key from <see cref="EventColors.Palette"/>; null (and files from before colours) means the accent.</param>
/// <param name="Remind">Minutes before the start; null (and files from before reminders) means none.</param>
/// <param name="Told">The reminder has been given.</param>
/// <param name="Again">It is to be told once more, when it starts.</param>
public sealed record CalendarEvent(Guid Id, DateOnly Date, TimeOnly Start, TimeOnly End, string Title, string? Color = null,
    int? Remind = null, bool Told = false, bool Again = false);

/// <summary>Colours an event can have: the Windows accent first, then vivid colours that read on the dark glass.</summary>
public static class EventColors
{
    public const string Accent = "accent";

    public static IReadOnlyList<(string Key, string? Hex)> Palette { get; } =
    [
        (Accent, null),
        ("red", "#FF453A"),
        ("orange", "#FF9F0A"),
        ("yellow", "#FFD60A"),
        ("green", "#30D158"),
        ("teal", "#40C8E0"),
        ("purple", "#BF5AF2"),
        ("pink", "#FF375F"),
    ];

    /// <summary>The colour for a key; null means the accent (also for a missing or unknown key).</summary>
    public static string? Hex(string? key) => Palette.FirstOrDefault(c => c.Key == key).Hex;
}

/// <summary>The days shown for a month: whole weeks, Monday to Sunday.</summary>
public static class MonthGrid
{
    public static IReadOnlyList<DateOnly> Days(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));    // back to Monday
        var end = last.AddDays((7 - (int)last.DayOfWeek) % 7);           // on to Sunday
        var days = new List<DateOnly>();
        for (var d = start; d <= end; d = d.AddDays(1)) days.Add(d);
        return days;
    }
}

public static class CalendarEvents
{
    public static IReadOnlyList<CalendarEvent> ForDay(IEnumerable<CalendarEvent> events, DateOnly day)
        => events.Where(e => e.Date == day).OrderBy(e => e.Start).ThenBy(e => e.End).ToList();
}

/// <summary>
/// The event editor's time boxes: hour and minute are separate, each with up/down arrows (hour by 1, minute by
/// 10); any other minute is typed by hand.
/// </summary>
public static class TimeInput
{
    private const int MinuteStep = 10;

    public static bool TryParseHour(string? text, out int hour) => TryParsePart(text, 23, out hour);
    public static bool TryParseMinute(string? text, out int minute) => TryParsePart(text, 59, out minute);

    private static bool TryParsePart(string? text, int max, out int value)
    {
        var s = text?.Trim() ?? "";
        return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value)
               && s.Length is >= 1 and <= 2 && value <= max;
    }

    /// <summary>One hour up or down, wrapping like a clock.</summary>
    public static int StepHour(int hour, int dir) => ((hour + Math.Sign(dir)) % 24 + 24) % 24;

    /// <summary>To the next ten minutes that way (a hand-typed 37 goes to 40 or 30), wrapping within the hour.</summary>
    public static int StepMinute(int minute, int dir)
    {
        var next = dir > 0
            ? (minute / MinuteStep + 1) * MinuteStep
            : (minute % MinuteStep == 0 ? minute - MinuteStep : minute / MinuteStep * MinuteStep);
        return (next % 60 + 60) % 60;
    }

    public static string TwoDigits(int value) => value.ToString("00", CultureInfo.InvariantCulture);

    public static string Format(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}

public static class EventRules
{
    private static readonly TimeOnly EndOfDay = new(23, 59);

    /// <summary>Today: the next full hour, for an hour (kept within the day). Another day: 09:00–10:00.</summary>
    public static (TimeOnly Start, TimeOnly End) DefaultSlot(DateTime now, DateOnly day)
    {
        if (day != DateOnly.FromDateTime(now)) return (new TimeOnly(9, 0), new TimeOnly(10, 0));
        var hour = Math.Min(now.Hour + 1, 23);
        return (new TimeOnly(hour, 0), hour == 23 ? EndOfDay : new TimeOnly(hour + 1, 0));
    }

    public static bool CanSave(string? title, TimeOnly start, TimeOnly end) => !string.IsNullOrWhiteSpace(title) && end > start;
}

/// <summary>The day numbers the big date rolls through when the selection moves, in date order.</summary>
public static class DayRoll
{
    public static IReadOnlyList<int> Steps(DateOnly from, DateOnly to, int max = 7)
    {
        var dir = to >= from ? 1 : -1;
        var all = new List<int>();
        for (var d = from; ; d = d.AddDays(dir))
        {
            all.Add(d.Day);
            if (d == to) break;
        }
        if (all.Count <= max) return all;
        // Too many to show: keep both ends and spread the rest evenly.
        return Enumerable.Range(0, max).Select(i => all[(int)Math.Round(i * (all.Count - 1) / (double)(max - 1))]).ToList();
    }
}

/// <summary>Events in events.json, written atomically. A missing or broken file is an empty calendar.</summary>
public sealed class EventStore(string folder)
{
    private string JsonPath => Path.Combine(folder, "events.json");

    public List<CalendarEvent> Load()
    {
        try
        {
            return File.Exists(JsonPath) ? JsonSerializer.Deserialize<List<CalendarEvent>>(File.ReadAllText(JsonPath)) ?? [] : [];
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return [];
        }
    }

    public void Save(IEnumerable<CalendarEvent> events)
    {
        Directory.CreateDirectory(folder);
        var tmp = JsonPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(events.ToList()));
        File.Move(tmp, JsonPath, overwrite: true);
    }
}
