namespace GlassNotch.Core.Power;

/// <summary>
/// Reads/writes the undocumented CloudStore "bluelightreductionstate" value. Experimental: only the
/// shape Windows writes after night light has been toggled once is understood; anything else is
/// reported as unknown.
/// </summary>
public static class NightLightBlob
{
    private const int StateIndex = 18, FlagIndex = 23, StampIndex = 10, StampLength = 5;
    private const byte StateOff = 0x13, StateOn = 0x15;

    public static bool IsKnown(byte[] d) =>
        d.Length >= 25 && d[0] == 0x43 && d[1] == 0x42 && d[2] == 0x01 && d[3] == 0x00
        && (d[StateIndex] == StateOff || (d[StateIndex] == StateOn && d[FlagIndex] == 0x10 && d[FlagIndex + 1] == 0x00));

    public static bool IsOn(byte[] d) => IsKnown(d) && d[StateIndex] == StateOn;

    public static byte[]? WithState(byte[] d, bool on) => WithState(d, on, DateTimeOffset.UtcNow);

    /// <summary>
    /// New blob with the requested state and its "last changed" stamp set to <paramref name="now"/>
    /// (Windows ignores a change whose stamp is not newer), or null when the format is unknown.
    /// </summary>
    public static byte[]? WithState(byte[] d, bool on, DateTimeOffset now)
    {
        if (!IsKnown(d)) return null;
        byte[] result;
        if (IsOn(d) == on) result = (byte[])d.Clone();
        else if (on)
            result = [.. d[..StateIndex], StateOn, .. d[(StateIndex + 1)..FlagIndex], 0x10, 0x00, .. d[FlagIndex..]];
        else
            result = [.. d[..StateIndex], StateOff, .. d[(StateIndex + 1)..FlagIndex], .. d[(FlagIndex + 2)..]];

        if (IsFiveByteVarint(result, StampIndex))
        {
            var seconds = now.ToUnixTimeSeconds();
            for (var i = 0; i < StampLength; i++)
            {
                var b = (byte)((seconds >> (7 * i)) & 0x7F);
                result[StampIndex + i] = i < StampLength - 1 ? (byte)(b | 0x80) : b;
            }
        }
        else
        {
            for (var i = StampIndex; i < StampIndex + StampLength; i++)
                if (result[i] != 0xFF) { result[i]++; break; }
        }
        return result;
    }

    private static bool IsFiveByteVarint(byte[] d, int start)
    {
        for (var i = 0; i < StampLength - 1; i++)
            if ((d[start + i] & 0x80) == 0) return false;
        return (d[start + StampLength - 1] & 0x80) == 0;
    }
}
