namespace Notchwick.Core.Settings;

/// <summary>
/// The app's folder under %APPDATA%. The app was called "GlassNotch" before; its folder is renamed once, so
/// settings, clipboard, calendar and the saved Windows banner settings carry over.
/// </summary>
public static class DataFolder
{
    public const string Name = "Notchwick";
    public const string LegacyName = "GlassNotch";

    /// <summary>Where the data is now. Changes nothing.</summary>
    public static string Locate(string appData)
    {
        var current = Path.Combine(appData, Name);
        var legacy = Path.Combine(appData, LegacyName);
        return !Directory.Exists(current) && Directory.Exists(legacy) ? legacy : current;
    }

    /// <summary>
    /// Renames the old folder if there is no new one yet, and returns the folder to use: the old one still when
    /// a file in it is locked (tried again at the next start). Call only while no other instance runs.
    /// </summary>
    public static string Migrate(string appData)
    {
        var current = Path.Combine(appData, Name);
        var found = Locate(appData);
        if (found == current) return current;
        try
        {
            Directory.Move(found, current);
            return current;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return found;
        }
    }
}
