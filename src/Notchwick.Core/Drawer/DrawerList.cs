namespace Notchwick.Core.Drawer;

public enum FileKind { Document, Image, Video, Audio, Archive }

/// <summary>A file in the drawer. Only its place is remembered: nothing is copied.</summary>
public sealed record DrawerItem(string Path, string Name, long Size)
{
    public FileKind Kind { get; } = System.IO.Path.GetExtension(Name).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".heic" or ".tif" or ".tiff" => FileKind.Image,
        ".mp4" or ".mov" or ".mkv" or ".avi" or ".webm" or ".m4v" or ".wmv" => FileKind.Video,
        ".mp3" or ".wav" or ".flac" or ".m4a" or ".ogg" or ".aac" => FileKind.Audio,
        ".zip" or ".rar" or ".7z" or ".gz" or ".tar" => FileKind.Archive,
        _ => FileKind.Document,
    };
}

/// <summary>What became of dropped paths.</summary>
public readonly record struct AddResult(int Added, int Folders, int Unreadable);

/// <summary>The files waiting in the drawer. Kept in memory only, so the list is empty after a restart.</summary>
public sealed class DrawerList
{
    private readonly List<DrawerItem> _items = [];

    public IReadOnlyList<DrawerItem> Items => _items;
    public long TotalSize => _items.Sum(i => i.Size);
    public event Action? Changed;

    /// <summary>Adds files; one that is already here is left as it is. Folders cannot be sent.</summary>
    public AddResult Add(IEnumerable<string> paths)
    {
        int added = 0, folders = 0, unreadable = 0;
        foreach (var path in paths)
        {
            if (_items.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
            if (Directory.Exists(path)) { folders++; continue; }
            if (Read(path) is not { } item) { unreadable++; continue; }
            _items.Add(item);
            added++;
        }
        if (added > 0) Changed?.Invoke();
        return new AddResult(added, folders, unreadable);
    }

    public void Remove(DrawerItem item)
    {
        if (_items.Remove(item)) Changed?.Invoke();
    }

    /// <summary>Empties the drawer and returns what was in it, for <see cref="Restore"/>.</summary>
    public IReadOnlyList<DrawerItem> Clear()
    {
        var before = _items.ToArray();
        if (before.Length == 0) return before;
        _items.Clear();
        Changed?.Invoke();
        return before;
    }

    /// <summary>Puts cleared files back in front of what was added since.</summary>
    public void Restore(IReadOnlyList<DrawerItem> items)
    {
        var missing = items.Where(i => _items.All(k => !string.Equals(k.Path, i.Path, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (missing.Length == 0) return;
        _items.InsertRange(0, missing);
        Changed?.Invoke();
    }

    /// <summary>Reads the sizes again before sending; returns the names of files that are gone.</summary>
    public IReadOnlyList<string> Refresh()
    {
        var gone = new List<string>();
        for (var i = 0; i < _items.Count; i++)
        {
            if (Read(_items[i].Path) is { } now) _items[i] = now;
            else gone.Add(_items[i].Name);
        }
        return gone;
    }

    private static DrawerItem? Read(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists ? new DrawerItem(file.FullName, file.Name, file.Length) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
    }
}
