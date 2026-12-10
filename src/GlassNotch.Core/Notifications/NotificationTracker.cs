namespace GlassNotch.Core.Notifications;

/// <summary>
/// Turns successive snapshots of notification ids into "newly arrived" ids. The first snapshot is a
/// baseline (whatever already sits in the Action Center is old news).
/// </summary>
public sealed class NotificationTracker
{
    private readonly HashSet<uint> _seen = [];
    private bool _hasBaseline;

    public IReadOnlyList<uint> Update(IEnumerable<uint> currentIds)
    {
        var current = currentIds.ToList();
        var fresh = new List<uint>();
        foreach (var id in current)
            if (_seen.Add(id) && _hasBaseline) fresh.Add(id);
        _hasBaseline = true;
        // Forget ids that left the Action Center so the set doesn't grow forever.
        _seen.IntersectWith(current);
        return fresh;
    }
}

public static class NotificationText
{
    /// <summary>Toast text lines → (title, body): first non-blank line, the rest joined with " · ".</summary>
    public static (string Title, string Body) Split(IEnumerable<string> lines)
    {
        var parts = lines.Select(l => l?.Trim() ?? "").Where(l => l.Length > 0).ToList();
        if (parts.Count == 0) return ("", "");
        return (parts[0], string.Join(" · ", parts.Skip(1)));
    }
}
