using System.Globalization;

namespace GlassNotch.Core.Audio;

public record AudioDevice(string Id, string Name, bool IsInput, bool IsDefault);

/// <summary>Snapshot of active endpoints split into outputs and inputs, sorted by name, with defaults marked.</summary>
public class AudioDeviceList
{
    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    public IReadOnlyList<AudioDevice> Outputs { get; private set; } = [];
    public IReadOnlyList<AudioDevice> Inputs { get; private set; } = [];

    public void Replace(IEnumerable<AudioDevice> all, string? defaultOutId, string? defaultInId)
    {
        var list = all.ToList();
        Outputs = list.Where(d => !d.IsInput)
            .Select(d => d with { IsDefault = d.Id == defaultOutId })
            .OrderBy(d => d.Name, ByName).ToList();
        Inputs = list.Where(d => d.IsInput)
            .Select(d => d with { IsDefault = d.Id == defaultInId })
            .OrderBy(d => d.Name, ByName).ToList();
    }
}
