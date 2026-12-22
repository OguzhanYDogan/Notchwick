using System.IO;
using Notchwick.Core.Diagnostics;
using Notchwick.Core.Settings;

namespace Notchwick.Services;

public static class Log
{
    private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    /// <summary>The app's data folder. Read it only after <see cref="MigrateFolder"/> has run.</summary>
    public static string Folder { get; private set; } = DataFolder.Locate(AppData);

    private static readonly object Gate = new();

    /// <summary>Carries the data over from the app's former name. Once at start-up, before anything reads it.</summary>
    public static void MigrateFolder() => Folder = DataFolder.Migrate(AppData);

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
