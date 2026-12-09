using Windows.Devices.Radios;
using WinRadioKind = Windows.Devices.Radios.RadioKind;

namespace GlassNotch.Services;

public enum RadioKind { WiFi, Bluetooth }

/// <summary>Wi-Fi / Bluetooth on-off through the WinRT radio API (same switch as Quick Settings).</summary>
public sealed class RadioService
{
    private bool? _access;

    /// <summary>null when the radio does not exist or access was denied.</summary>
    public async Task<bool?> GetAsync(RadioKind kind)
    {
        var radio = await FindAsync(kind);
        return radio == null ? null : radio.State == RadioState.On;
    }

    public async Task SetAsync(RadioKind kind, bool on)
    {
        var radio = await FindAsync(kind);
        if (radio == null) return;
        var result = await radio.SetStateAsync(on ? RadioState.On : RadioState.Off);
        if (result != RadioAccessStatus.Allowed) Log.Error("radio.set", new InvalidOperationException($"{kind}: {result}"));
    }

    private async Task<Radio?> FindAsync(RadioKind kind)
    {
        try
        {
            _access ??= await Radio.RequestAccessAsync() == RadioAccessStatus.Allowed;
            if (_access != true) return null;
            var target = kind == RadioKind.WiFi ? WinRadioKind.WiFi : WinRadioKind.Bluetooth;
            return (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == target);
        }
        catch (Exception e)
        {
            Log.Error("radio.find", e);
            return null;
        }
    }
}
