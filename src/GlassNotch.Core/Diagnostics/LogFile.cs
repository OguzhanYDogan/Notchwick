namespace GlassNotch.Core.Diagnostics;

/// <summary>
/// A size-capped log: once the file reaches the limit it becomes "*.old.txt" (replacing the previous one) and a
/// new file starts, so the two together never take much more than twice the limit.
/// </summary>
public static class LogFile
{
    public const long DefaultMaxBytes = 1024 * 1024;

    public static void Append(string path, string text, long maxBytes = DefaultMaxBytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var file = new FileInfo(path);
        if (file.Exists && file.Length >= maxBytes)
            File.Move(path, Path.ChangeExtension(path, ".old" + Path.GetExtension(path)), overwrite: true);
        File.AppendAllText(path, text);
    }
}
