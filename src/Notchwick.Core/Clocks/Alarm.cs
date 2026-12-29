using System.Text.RegularExpressions;

namespace Notchwick.Core.Clocks;

/// <summary>An alarm rings until it is stopped; a reminder sounds once. Times are the local time on the wall.</summary>
public sealed class Alarm
{
    public int Hour { get; set; }
    public int Minute { get; set; }
    public string Name { get; set; } = "";
    public bool IsReminder { get; set; }
    /// <summary>0 is Monday. None: rings once and turns itself off.</summary>
    public List<int> Days { get; set; } = [];
    public bool IsOn { get; set; }
    /// <summary>When it rings next. Kept in the file, so one that came while the app was closed is noticed.</summary>
    public DateTime? NextAt { get; set; }
    /// <summary>Put off: rings then, also when it is off by now.</summary>
    public DateTime? SnoozedTo { get; set; }

    /// <summary>The first time after now that its hour and days say.</summary>
    public DateTime Next(DateTime now)
    {
        var today = DateTime.SpecifyKind(now.Date, DateTimeKind.Unspecified);
        for (var d = 0; d < 8; d++)
        {
            var at = today.AddDays(d).AddHours(Hour).AddMinutes(Minute);
            if (at > now && (Days.Count == 0 || Days.Contains(((int)at.DayOfWeek + 6) % 7))) return at;
        }
        return today.AddDays(1).AddHours(Hour).AddMinutes(Minute); // only with days that do not exist
    }

    public void Switch(bool on, DateTime now) => (IsOn, NextAt, SnoozedTo) = (on, on ? Next(now) : null, null);

    public void Snooze(DateTime now, TimeSpan time) => SnoozedTo = DateTime.SpecifyKind(now + time, DateTimeKind.Unspecified);

    /// <summary>The next time it will sound, for whatever reason.</summary>
    public DateTime? Due => SnoozedTo is { } s && (NextAt is not { } n || s < n) ? s : NextAt;

    /// <summary>Whether it is time. If so it is set to its next time (or turned off), and tells how late this is.</summary>
    public TimeSpan? TakeDue(DateTime now)
    {
        // The clock was far ahead and has been put right: do not wait for a day that is weeks away.
        if (IsOn && (NextAt == null || NextAt > now.AddDays(8))) NextAt = Next(now);
        if (Due is not { } due || due > now) return null;
        SnoozedTo = null;
        if (NextAt is { } next && next <= now)
        {
            IsOn = IsOn && Days.Count > 0;
            NextAt = IsOn ? Next(now) : null;
        }
        return DateTime.SpecifyKind(now, DateTimeKind.Unspecified) - due;
    }
}

public static partial class AlarmText
{
    private static readonly string[] Short = ["Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz"];
    public static IReadOnlyList<string> DayNames => Short;

    public static string Days(IReadOnlyCollection<int> days)
    {
        var set = days.Where(d => d is >= 0 and < 7).Distinct().Order().ToList();
        if (set.Count == 0) return "bir kez";
        if (set.Count == 7) return "her gün";
        if (set.SequenceEqual([0, 1, 2, 3, 4])) return "hafta içi";
        if (set.SequenceEqual([5, 6])) return "hafta sonu";
        return string.Join(' ', set.Select(d => Short[d]));
    }

    /// <summary>"3 sa 20 dk sonra".</summary>
    public static string In(TimeSpan time)
    {
        var minutes = (int)Math.Round(time.TotalMinutes);
        var hours = minutes / 60;
        if (hours >= 24) return $"{hours / 24} gün sonra";
        if (minutes < 1) return "birazdan";
        if (hours == 0) return $"{minutes} dk sonra";
        return minutes % 60 == 0 ? $"{hours} sa sonra" : $"{hours} sa {minutes % 60} dk sonra";
    }

    /// <summary>"9:30", "09.30" or "0930".</summary>
    public static bool TryParse(string? text, out int hour, out int minute)
    {
        (hour, minute) = (0, 0);
        if (TimePattern().Match(text?.Trim() ?? "") is not { Success: true } m) return false;
        (hour, minute) = (int.Parse(m.Groups[1].ValueSpan), int.Parse(m.Groups[2].ValueSpan));
        return hour < 24 && minute < 60;
    }

    [GeneratedRegex(@"^([0-9]{1,2})[:.]?([0-9]{2})$")]
    private static partial Regex TimePattern();
}

public static class ClockText
{
    /// <summary>What is left, "4:59" or "1:04:59": a second that has begun still counts.</summary>
    public static string Left(TimeSpan time) => Whole(Math.Max(0, (int)Math.Ceiling(time.TotalSeconds - 0.001)));

    /// <summary>A length in words, "2 dakika 30 saniye".</summary>
    public static string Words(TimeSpan time)
    {
        var s = (int)Math.Round(time.TotalSeconds);
        return s < 60 ? $"{s} saniye" : s % 60 == 0 ? $"{s / 60} dakika" : $"{s / 60} dakika {s % 60} saniye";
    }

    /// <summary>What has passed, in full seconds.</summary>
    public static string Passed(TimeSpan time) => Whole((int)time.TotalSeconds);

    /// <summary>With tenths, "1:04,3".</summary>
    public static string Tenths(TimeSpan time) => $"{Whole((int)time.TotalSeconds)},{time.Milliseconds / 100}";

    private static string Whole(int s) => s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
}
