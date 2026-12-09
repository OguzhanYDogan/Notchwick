using System.IO;

namespace GlassNotch.Services;

public static class Log
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassNotch");

    private static readonly object Gate = new();

    public static void Error(string context, Exception? e)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, "log.txt"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{context}] {e}{Environment.NewLine}");
            }
        }
        catch { /* logging must never throw */ }
    }
}
