using System.Globalization;

namespace GlassNotch.Core.Notifications;

/// <summary>"How long ago" text for the notifications list.</summary>
public static class RelativeTime
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Format(DateTimeOffset created, DateTimeOffset now)
    {
        var ago = now - created;
        if (ago < TimeSpan.FromMinutes(1)) return "şimdi"; // also a clock that is slightly ahead
        if (ago < TimeSpan.FromHours(1)) return $"{(int)ago.TotalMinutes} dk";
        var day = created.ToOffset(now.Offset).Date;
        if (day == now.Date) return $"{(int)ago.TotalHours} sa";
        if (day == now.Date.AddDays(-1)) return "dün";
        return day.ToString("d MMM", Turkish);
    }
}

/// <summary>What changed between the ids GlassNotch knows and those in the Action Center now.</summary>
public static class NotificationSync
{
    public static (IReadOnlyList<uint> Added, IReadOnlyList<uint> Removed) Diff(IEnumerable<uint> known, IEnumerable<uint> current)
    {
        var knownSet = known.ToHashSet();
        var currentList = current.ToList();
        var currentSet = currentList.ToHashSet();
        return (currentList.Where(id => !knownSet.Contains(id)).ToList(),
                knownSet.Where(id => !currentSet.Contains(id)).ToList());
    }
}
