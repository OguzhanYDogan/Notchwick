using GlassNotch.Core.Notifications;
using Xunit;

namespace GlassNotch.Tests;

public class NotificationTrackerTests
{
    [Fact]
    public void First_poll_is_a_baseline_and_reports_nothing()
    {
        var t = new NotificationTracker();
        Assert.Empty(t.Update([1, 2, 3]));
    }

    [Fact]
    public void Reports_only_ids_not_seen_before()
    {
        var t = new NotificationTracker();
        t.Update([1, 2]);
        Assert.Equal([3u, 4u], t.Update([1, 2, 3, 4]));
        Assert.Empty(t.Update([1, 2, 3, 4]));
    }

    [Fact]
    public void A_dismissed_notification_is_not_reported_again_when_still_known()
    {
        var t = new NotificationTracker();
        t.Update([1]);
        t.Update([1, 2]);
        Assert.Empty(t.Update([2]));    // 1 dismissed
        Assert.Empty(t.Update([2]));
    }

    [Fact]
    public void Empty_first_poll_still_counts_as_baseline()
    {
        var t = new NotificationTracker();
        Assert.Empty(t.Update([]));
        Assert.Equal([7u], t.Update([7]));
    }
}

public class NotificationTextTests
{
    [Fact]
    public void First_line_is_title_rest_is_body()
    {
        var (title, body) = NotificationText.Split(["Yeni posta", "Ali Veli", "Toplantı yarın 10:00"]);
        Assert.Equal("Yeni posta", title);
        Assert.Equal("Ali Veli · Toplantı yarın 10:00", body);
    }

    [Fact]
    public void Blank_lines_are_skipped()
    {
        var (title, body) = NotificationText.Split(["", "  ", "Ekran görüntüsü yüklendi", " "]);
        Assert.Equal("Ekran görüntüsü yüklendi", title);
        Assert.Equal("", body);
    }

    [Fact]
    public void No_text_gives_empty_strings()
    {
        var (title, body) = NotificationText.Split([]);
        Assert.Equal("", title);
        Assert.Equal("", body);
    }
}
