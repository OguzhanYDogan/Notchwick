using System.Globalization;

namespace Notchwick.Core.Audio;

/// <summary>What a device looks like; decides its icon.</summary>
public enum DeviceForm { Other, Speakers, Headphones, Microphone, Screen }

public record AudioDevice(string Id, string Name, bool IsInput, bool IsDefault, DeviceForm Form = DeviceForm.Other)
{
    /// <summary>The name without its hardware part: "Kulaklık" for "Kulaklık (G20 Pro)".</summary>
    public string Title => Detail.Length > 0 ? Name[..Name.IndexOf('(')].TrimEnd() : Name;

    /// <summary>The hardware part of the name, empty if there is none (or nothing before it to show as the title).</summary>
    public string Detail => Name.IndexOf('(') > 0 && AudioDeviceList.Hardware(Name) is var h && h != Name ? h : "";

    private static readonly string[] HeadphoneWords = ["kulaklık", "headphone", "headset", "earphone", "earbud"];

    /// <summary>
    /// From the Windows endpoint form factor (EndpointFormFactor; null if the device does not say). Some USB headsets
    /// report themselves as speakers, so a name that says headphones wins.
    /// </summary>
    public static DeviceForm FormOf(uint? formFactor, bool isInput, string name = "") => formFactor switch
    {
        _ when !isInput && HeadphoneWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase)) => DeviceForm.Headphones,
        3 or 5 or 6 when !isInput => DeviceForm.Headphones, // headphones, headset, handset
        9 when !isInput => DeviceForm.Screen,               // sound over HDMI or DisplayPort
        _ => isInput ? DeviceForm.Microphone : DeviceForm.Speakers,
    };
}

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

    /// <summary>Marks a device as the default of its kind; the other kind stays as it is. An unknown id changes nothing.</summary>
    public void Choose(string id)
    {
        if (Outputs.Any(d => d.Id == id)) Outputs = Mark(Outputs, id);
        if (Inputs.Any(d => d.Id == id)) Inputs = Mark(Inputs, id);
    }

    private static List<AudioDevice> Mark(IEnumerable<AudioDevice> devices, string id)
        => devices.Select(d => d with { IsDefault = d.Id == id }).ToList();

    private static List<AudioDevice> Sort(IEnumerable<AudioDevice> devices)
        => devices.OrderBy(d => Hardware(d.Name), ByName).ThenBy(d => d.Name, ByName).ToList();

    /// <summary>The part of an endpoint name in parentheses ("Kulaklık (G20 Pro)" gives "G20 Pro"); the whole name if there is none.</summary>
    public static string Hardware(string name)
    {
        var open = name.IndexOf('(');
        return open >= 0 && name.EndsWith(')') ? name[(open + 1)..^1] : name;
    }
}
