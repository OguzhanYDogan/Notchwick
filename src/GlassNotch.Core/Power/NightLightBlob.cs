namespace GlassNotch.Core.Power;

/// <summary>
/// Reads/writes the undocumented CloudStore "bluelightreductionstate" value. Experimental: only the
/// shape Windows writes after night light has been toggled once is understood; anything else is
/// reported as unknown so the caller can fall back to the Settings page.
/// </summary>
public static class NightLightBlob
{
    private const int StateIndex = 18, FlagIndex = 23;
    private const byte StateOff = 0x13, StateOn = 0x15;

    public static bool IsKnown(byte[] d) =>
        d.Length >= 25 && d[0] == 0x43 && d[1] == 0x42 && d[2] == 0x01 && d[3] == 0x00
        && (d[StateIndex] == StateOff || (d[StateIndex] == StateOn && d[FlagIndex] == 0x10 && d[FlagIndex + 1] == 0x00));

    public static bool IsOn(byte[] d) => IsKnown(d) && d[StateIndex] == StateOn;

    /// <summary>New blob with the requested state and a bumped timestamp, or null when the format is unknown.</summary>
    public static byte[]? WithState(byte[] d, bool on)
    {
        if (!IsKnown(d)) return null;
        byte[] result;
        if (IsOn(d) == on) result = (byte[])d.Clone();
        else if (on)
            result = [.. d[..StateIndex], StateOn, .. d[(StateIndex + 1)..FlagIndex], 0x10, 0x00, .. d[FlagIndex..]];
        else
            result = [.. d[..StateIndex], StateOff, .. d[(StateIndex + 1)..FlagIndex], .. d[(FlagIndex + 2)..]];

        for (var i = 10; i < 15; i++)
            if (result[i] != 0xFF) { result[i]++; break; }
        return result;
    }
}
