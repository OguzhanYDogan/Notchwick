using System.IO;
using GlassNotch.Core.Diagnostics;

namespace GlassNotch.Services;

public static class Log
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassNotch");

    private static readonly object Gate = new();

    /// <summary>Writes to log.txt; past 1 MB it moves to log.old.txt and a new file starts.</summary>
    public static void Error(string context, Exception? e)
    {
        try
        {
            lock (Gate)
            {
                LogFile.Append(Path.Combine(Folder, "log.txt"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{context}] {e}{Environment.NewLine}");
            }
        }
        catch { /* logging must never throw */ }
    }
}
