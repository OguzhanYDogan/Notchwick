using System.Text.Json;

namespace GlassNotch.Core.Notifications;

/// <summary>
/// One app's notification settings (HKCU\...\Notifications\Settings\&lt;app&gt;). A missing value means
/// Windows' default, which is "on" for both.
/// </summary>
public sealed record AppBannerState(string AppKey, int? ShowBanner, int? ShowInActionCenter);

public sealed record BannerHide(IReadOnlyList<string> ToHide, IReadOnlyDictionary<string, int?> Backup);

/// <summary>What to put back for one app: null deletes the value (back to Windows' default).</summary>
public sealed record BannerRestore(string AppKey, int? Value);

/// <summary>Turns Windows' toast banners off per app and back on, touching only what it turned off itself.</summary>
public static class BannerPlan
{
    public static BannerHide Hide(IEnumerable<AppBannerState> apps, IReadOnlyDictionary<string, int?> backup)
    {
        var newBackup = new Dictionary<string, int?>(backup);
        var toHide = new List<string>();
        foreach (var app in apps)
        {
            if (newBackup.ContainsKey(app.AppKey)) continue; // already ours
            if (app.ShowBanner == 0) continue;               // the user's own choice
            if (app.ShowInActionCenter == 0) continue;       // the notch would never see these
            newBackup[app.AppKey] = app.ShowBanner;
            toHide.Add(app.AppKey);
        }
        return new BannerHide(toHide, newBackup);
    }

    public static IReadOnlyList<BannerRestore> Restore(IReadOnlyDictionary<string, int?> backup, IEnumerable<AppBannerState> current)
    {
        var now = current.ToDictionary(a => a.AppKey, a => a.ShowBanner, StringComparer.OrdinalIgnoreCase);
        return backup
            .Where(b => now.TryGetValue(b.Key, out var v) && v == 0) // still off as we left it
            .Select(b => new BannerRestore(b.Key, b.Value))
            .ToList();
    }
}

/// <summary>
/// The original values, saved before anything is changed. Its existence also means "banners are hidden by
/// GlassNotch", so a crash is undone at the next start.
/// </summary>
public sealed class BannerBackupStore(string path)
{
    public string Path { get; } = path;

    public Dictionary<string, int?>? Load()
    {
        try
        {
            return File.Exists(Path) ? JsonSerializer.Deserialize<Dictionary<string, int?>>(File.ReadAllText(Path)) : null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    public void Save(IReadOnlyDictionary<string, int?> backup)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
        var tmp = Path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(backup));
        File.Move(tmp, Path, overwrite: true);
    }

    public void Delete()
    {
        if (File.Exists(Path)) File.Delete(Path);
    }
}
