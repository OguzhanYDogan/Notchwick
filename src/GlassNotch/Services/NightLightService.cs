using GlassNotch.Core.Power;
using Microsoft.Win32;

namespace GlassNotch.Services;

/// <summary>Experimental night light toggle through the CloudStore registry value; see <see cref="NightLightBlob"/>.</summary>
public sealed class NightLightService
{
    private const string Key =
        @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\" +
        @"default$windows.data.bluelightreduction.bluelightreductionstate\" +
        @"windows.data.bluelightreduction.bluelightreductionstate";

    /// <summary>null when the value is missing or in a format we don't understand.</summary>
    public bool? Get()
    {
        var d = Read();
        return d != null && NightLightBlob.IsKnown(d) ? NightLightBlob.IsOn(d) : null;
    }

    /// <summary>False when the value could not be written (caller opens the Settings page instead).</summary>
    public bool TrySet(bool on)
    {
        try
        {
            var d = Read();
            var next = d == null ? null : NightLightBlob.WithState(d, on);
            if (next == null) return false;
            using var k = Registry.CurrentUser.OpenSubKey(Key, writable: true);
            if (k == null) return false;
            k.SetValue("Data", next, RegistryValueKind.Binary);
            return true;
        }
        catch (Exception e)
        {
            Log.Error("nightlight.set", e);
            return false;
        }
    }

    private static byte[]? Read()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue("Data") as byte[];
        }
        catch { return null; }
    }
}
