using System.Text.Json;
using System.Text.RegularExpressions;

namespace Notchwick.Core.Updates;

/// <summary>A published version, read from GitHub's answer for the latest release.</summary>
/// <param name="Version">"1.6.0".</param>
/// <param name="Notes">The first few points of its notes, a few words each.</param>
public sealed partial record Release(string Version, IReadOnlyList<string> Notes)
{
    private const int MaxNotes = 3, MaxNoteLength = 60;

    /// <summary>Null when the text is not such an answer, or is a draft or a trial version.</summary>
    public static Release? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object || Flag(r, "draft") || Flag(r, "prerelease")) return null;
            var version = (Text(r, "tag_name") ?? "").TrimStart('v');
            return Number(version) == null ? null : new Release(version, NotesOf(Text(r, "body") ?? ""));
        }
        catch (JsonException) { return null; }
    }

    private static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
    private static string? Text(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static Version? Number(string text)
        => VersionText().IsMatch(text) && System.Version.TryParse(text, out var v) ? v : null;

    public bool IsNewerThan(string current) => Number(Version) is { } mine && Number(current) is { } theirs && mine > theirs;

    /// <summary>The points of the notes. Of "**Timer:** turn the ring" only "Timer": there is room for no more.</summary>
    public static IReadOnlyList<string> NotesOf(string body)
    {
        var notes = new List<string>();
        foreach (var line in body.Split('\n').Select(l => l.Trim()))
        {
            if (line.StartsWith("## What's Changed", StringComparison.OrdinalIgnoreCase)) break; // the list GitHub adds by itself
            if (!line.StartsWith("- ") && !line.StartsWith("* ")) continue;
            var text = line[2..].Trim();
            if (Bold().Match(text) is { Success: true } bold) text = bold.Groups[1].Value;
            text = Link().Replace(text, "$1").Replace("**", "").Replace("`", "").Trim().TrimEnd(':', '.');
            if (text.Length == 0) continue;
            notes.Add(text.Length <= MaxNoteLength ? text : text[..(MaxNoteLength - 1)].TrimEnd() + "…");
            if (notes.Count == MaxNotes) break;
        }
        return notes;
    }

    [GeneratedRegex(@"^\d{1,5}\.\d{1,5}\.\d{1,5}$")] private static partial Regex VersionText();
    [GeneratedRegex(@"^\*\*(.+?)\*\*")] private static partial Regex Bold();
    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")] private static partial Regex Link();
}

/// <summary>What was found last and when, so that a restart neither asks again nor forgets it.</summary>
public sealed record UpdateState(DateTime? CheckedAt = null, Release? Latest = null)
{
    private static readonly TimeSpan Every = TimeSpan.FromDays(1);

    /// <summary>Once a day; also when the last time lies in the future (the clock was changed).</summary>
    public bool IsDue(DateTime utc) => CheckedAt is not { } at || at > utc || utc - at >= Every;
}

/// <summary>The state in update.json. A missing or broken file means: never asked.</summary>
public sealed class UpdateStore(string folder)
{
    private string JsonPath => Path.Combine(folder, "update.json");

    public UpdateState Load()
    {
        try
        {
            var state = File.Exists(JsonPath) ? JsonSerializer.Deserialize<UpdateState>(File.ReadAllText(JsonPath)) : null;
            return state is { Latest: { Version: null } or { Notes: null } } ? new() : state ?? new();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException) { return new(); }
    }

    public void Save(UpdateState state)
    {
        Directory.CreateDirectory(folder);
        var tmp = JsonPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(state));
        File.Move(tmp, JsonPath, overwrite: true);
    }
}
