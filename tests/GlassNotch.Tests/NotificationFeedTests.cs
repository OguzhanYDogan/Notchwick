using GlassNotch.Core.Notifications;
using Xunit;

namespace GlassNotch.Tests;

public class NotificationFeedTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 15, 30, 0, TimeSpan.FromHours(3));

    [Theory]
    [InlineData(0, "şimdi")]
    [InlineData(59, "şimdi")]
    [InlineData(60, "1 dk")]
    [InlineData(59 * 60 + 59, "59 dk")]
    [InlineData(60 * 60, "1 sa")]
    [InlineData(15 * 60 * 60 + 30 * 60, "15 sa")] // 00:00 the same day
    public void Same_day_counts_seconds_minutes_hours(int secondsAgo, string expected)
        => Assert.Equal(expected, RelativeTime.Format(Now.AddSeconds(-secondsAgo), Now));

    [Fact]
    public void Previous_day_is_dun()
        => Assert.Equal("dün", RelativeTime.Format(new DateTimeOffset(2026, 12, 10, 23, 0, 0, Now.Offset), Now));

    [Fact]
    public void Older_shows_the_date()
        => Assert.Equal("8 Ara", RelativeTime.Format(new DateTimeOffset(2026, 12, 8, 9, 0, 0, Now.Offset), Now));

    [Fact]
    public void Late_yesterday_within_the_hour_still_counts_minutes()
        => Assert.Equal("10 dk", RelativeTime.Format(new DateTimeOffset(2026, 12, 10, 23, 55, 0, Now.Offset),
                                                     new DateTimeOffset(2026, 12, 11, 0, 5, 0, Now.Offset)));

    [Fact]
    public void Future_time_from_clock_skew_is_now()
        => Assert.Equal("şimdi", RelativeTime.Format(Now.AddMinutes(2), Now));

    [Fact]
    public void Diff_reports_added_and_removed_ids()
    {
        var (added, removed) = NotificationSync.Diff([1, 2, 3], [2, 3, 4, 5]);
        Assert.Equal([4u, 5u], added);
        Assert.Equal([1u], removed);
    }

    [Fact]
    public void Diff_of_the_same_set_is_empty()
    {
        var (added, removed) = NotificationSync.Diff([1, 2], [2, 1]);
        Assert.Empty(added);
        Assert.Empty(removed);
    }

    [Fact]
    public void Diff_from_nothing_adds_everything()
    {
        var (added, removed) = NotificationSync.Diff([], [7, 8]);
        Assert.Equal([7u, 8u], added);
        Assert.Empty(removed);
    }
}
