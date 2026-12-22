using System.Text.Json;

namespace GlassNotch.Core.Meetings;

/// <summary>
/// The call on record, so a restart of GlassNotch mid-call keeps counting from when you joined.
/// </summary>
/// <param name="ProcessStartUtc">When the app's process started: tells a reused process id apart.</param>
/// <param name="SeenUtc">Last time GlassNotch saw the call still going on.</param>
public sealed record SavedMeeting(uint ProcessId, DateTime ProcessStartUtc, DateTime StartedUtc, DateTime SeenUtc);

public static class MeetingResume
{
    /// <summary>How long a saved call stays believable: a restart takes seconds, a closed GlassNotch longer.</summary>
    public static readonly TimeSpan MaxGap = TimeSpan.FromMinutes(2);

    /// <summary>
    /// When the call now going on in <paramref name="pid"/> started: the saved start if it is the same call,
    /// seen moments ago, otherwise now.
    /// </summary>
    public static DateTime StartOf(SavedMeeting? saved, uint pid, DateTime processStartUtc, DateTime nowUtc)
    {
        if (saved == null || saved.ProcessId != pid) return nowUtc;
        if ((saved.ProcessStartUtc - processStartUtc).Duration() > TimeSpan.FromSeconds(1)) return nowUtc;
        if (nowUtc - saved.SeenUtc > MaxGap || saved.StartedUtc > nowUtc) return nowUtc;
        return saved.StartedUtc;
    }
}

/// <summary>meeting.json in the app's folder: the call going on, if any.</summary>
public sealed class MeetingStore(string folder)
{
    private string JsonPath => Path.Combine(folder, "meeting.json");

    public SavedMeeting? Load()
    {
        try
        {
            return File.Exists(JsonPath) ? JsonSerializer.Deserialize<SavedMeeting>(File.ReadAllText(JsonPath)) : null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    public void Save(SavedMeeting meeting)
    {
        Directory.CreateDirectory(folder);
        var tmp = JsonPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(meeting));
        File.Move(tmp, JsonPath, overwrite: true);
    }

    public void Clear()
    {
        try { File.Delete(JsonPath); } catch (IOException) { /* next save overwrites it */ }
    }
}
