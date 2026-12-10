namespace GlassNotch.Core.Taskbar;

/// <summary>
/// A file on disk that says "the Windows taskbar is hidden by us".
/// It is written before hiding and removed after restoring, so a crash,
/// a kill or the next launch can tell that the taskbar must be brought back.
/// </summary>
public sealed class RecoveryMarker
{
    private readonly string _path;

    public RecoveryMarker(string path) => _path = path;

    public bool IsSet => File.Exists(_path);

    public void Set()
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        // Flush to disk before returning: the process may be killed right after hiding.
        using var fs = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.Read);
        var bytes = System.Text.Encoding.UTF8.GetBytes(DateTime.UtcNow.ToString("O"));
        fs.Write(bytes, 0, bytes.Length);
        fs.Flush(flushToDisk: true);
    }

    public void Clear()
    {
        try { File.Delete(_path); }
        catch (DirectoryNotFoundException) { }
    }
}
