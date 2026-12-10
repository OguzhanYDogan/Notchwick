using GlassNotch.Core.Notifications;
using Xunit;

namespace GlassNotch.Tests;

public class BannerPlanTests
{
    private static AppBannerState App(string key, int? banner = null, int? center = null) => new(key, banner, center);

    [Fact]
    public void Hide_turns_off_banners_and_remembers_the_original_value()
    {
        var plan = BannerPlan.Hide([App("a"), App("b", banner: 1)], new Dictionary<string, int?>());
        Assert.Equal(["a", "b"], plan.ToHide);
        Assert.Equal(new Dictionary<string, int?> { ["a"] = null, ["b"] = 1 }, plan.Backup);
    }

    [Fact]
    public void Hide_leaves_apps_the_user_already_silenced_alone()
    {
        var plan = BannerPlan.Hide([App("a", banner: 0)], new Dictionary<string, int?>());
        Assert.Empty(plan.ToHide);
        Assert.Empty(plan.Backup); // so restoring never turns them on
    }

    [Fact]
    public void Hide_skips_apps_not_shown_in_the_notification_center()
    {
        // Their toasts never reach the notch; without a banner they would be lost entirely.
        var plan = BannerPlan.Hide([App("a", center: 0)], new Dictionary<string, int?>());
        Assert.Empty(plan.ToHide);
    }

    [Fact]
    public void Hide_again_keeps_the_first_backup_and_adds_only_new_apps()
    {
        var backup = new Dictionary<string, int?> { ["a"] = 1 };
        var plan = BannerPlan.Hide([App("a", banner: 0), App("new")], backup);
        Assert.Equal(["new"], plan.ToHide);
        Assert.Equal(new Dictionary<string, int?> { ["a"] = 1, ["new"] = null }, plan.Backup);
    }

    [Fact]
    public void Restore_puts_back_what_was_there_unless_the_user_changed_it_since()
    {
        var backup = new Dictionary<string, int?> { ["a"] = null, ["b"] = 1, ["c"] = null, ["gone"] = null };
        var current = new[] { App("a", banner: 0), App("b", banner: 0), App("c", banner: 1) };

        var steps = BannerPlan.Restore(backup, current);

        Assert.Equal([new BannerRestore("a", null), new BannerRestore("b", 1)], steps);
    }

    [Fact]
    public void Backup_store_round_trips_and_deletes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gn-banner-{Guid.NewGuid():N}.json");
        var store = new BannerBackupStore(path);
        Assert.Null(store.Load());

        store.Save(new Dictionary<string, int?> { ["a"] = null, ["b"] = 1 });
        Assert.Equal(new Dictionary<string, int?> { ["a"] = null, ["b"] = 1 }, store.Load());

        store.Delete();
        Assert.Null(store.Load());
    }
}
