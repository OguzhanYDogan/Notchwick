using System.Globalization;

namespace GlassNotch.Core.Audio;

public record AudioDevice(string Id, string Name, bool IsInput, bool IsDefault);

/// <summary>
/// Snapshot of active endpoints split into outputs and inputs, with defaults marked. Both columns are sorted by
/// hardware first (Windows names endpoints "Kind (hardware)"), then by name, so a headset's speaker and its
/// microphone sit on the same row.
/// </summary>
public class AudioDeviceList
{
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    public IReadOnlyList<AudioDevice> Outputs { get; private set; } = [];
    public IReadOnlyList<AudioDevice> Inputs { get; private set; } = [];

    public void Replace(IEnumerable<AudioDevice> all, string? defaultOutId, string? defaultInId)
    {
        var list = all.ToList();
        Outputs = Sort(list.Where(d => !d.IsInput).Select(d => d with { IsDefault = d.Id == defaultOutId }));
        Inputs = Sort(list.Where(d => d.IsInput).Select(d => d with { IsDefault = d.Id == defaultInId }));
    }

    private static List<AudioDevice> Sort(IEnumerable<AudioDevice> devices)
        => devices.OrderBy(d => Hardware(d.Name), ByName).ThenBy(d => d.Name, ByName).ToList();

    /// <summary>The part of an endpoint name in parentheses ("Kulaklık (G20 Pro)" gives "G20 Pro"); the whole name if there is none.</summary>
    public static string Hardware(string name)
    {
        var open = name.IndexOf('(');
        return open >= 0 && name.EndsWith(')') ? name[(open + 1)..^1] : name;
    }
}
