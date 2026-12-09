using GlassNotch.Core.Power;

namespace GlassNotch.Tests;

public class NightLightBlobTests
{
    // Shape of the CloudStore "bluelightreductionstate" value once night light has been toggled at least once.
    private static byte[] Off() =>
    [
        0x43, 0x42, 0x01, 0x00, 0x0A, 0x02, 0x01, 0x00, 0x2A, 0x06, 0x9B, 0xC5, 0xD3, 0xC1, 0x06, 0x2A,
        0x2B, 0x0E, 0x13, 0x43, 0x42, 0x01, 0x00, 0xD0, 0x0A, 0x02, 0xC6, 0x14, 0x8C, 0x86, 0xA8, 0xC0,
        0xE2, 0x8F, 0xD8, 0xEC, 0x01, 0x00, 0x00, 0x00, 0x00,
    ];

    [Fact]
    public void OffBlob_ReadsOff() => Assert.False(NightLightBlob.IsOn(Off()));

    [Fact]
    public void TurnOn_ThenRead_IsOn()
    {
        var on = NightLightBlob.WithState(Off(), true);
        Assert.NotNull(on);
        Assert.True(NightLightBlob.IsOn(on!));
        Assert.Equal(Off().Length + 2, on!.Length);
    }

    [Fact]
    public void TurnOnThenOff_RestoresPayload()
    {
        var back = NightLightBlob.WithState(NightLightBlob.WithState(Off(), true)!, false)!;
        Assert.False(NightLightBlob.IsOn(back));
        Assert.Equal(Off()[15..], back[15..]); // everything after the timestamp is unchanged
    }

    [Fact]
    public void Write_BumpsTimestamp()
    {
        var on = NightLightBlob.WithState(Off(), true)!;
        Assert.NotEqual(Off()[10..15], on[10..15]);
    }

    [Fact]
    public void UnknownFormat_ReturnsNull()
    {
        byte[] fresh = [0x43, 0x42, 0x01, 0x00, 0x0A, 0x02, 0x01, 0x00, 0x2A, 0x2A, 0x00, 0x00, 0x00];
        Assert.Null(NightLightBlob.WithState(fresh, true));
        Assert.False(NightLightBlob.IsKnown(fresh));
    }
}

public class NightLightBlobTimestampTests
{
    // Exact value read from a Windows 11 machine after toggling night light off in Quick Settings.
    private static readonly byte[] RealOff =
    [
        0x43, 0x42, 0x01, 0x00, 0x0A, 0x02, 0x01, 0x00, 0x2A, 0x06, 0xD2, 0x8D, 0xE4, 0xD8, 0x06, 0x2A,
        0x2B, 0x0E, 0x13, 0x43, 0x42, 0x01, 0x00, 0xD0, 0x0A, 0x02, 0xC6, 0x14, 0xFC, 0xFB, 0xFA, 0xBE,
        0x91, 0xF6, 0xE1, 0xEE, 0x01, 0x00, 0x00, 0x00, 0x00,
    ];

    private static long Varint(byte[] d, int start, int len)
    {
        long v = 0;
        for (var i = 0; i < len; i++) v |= (long)(d[start + i] & 0x7F) << (7 * i);
        return v;
    }

    [Fact]
    public void RealBlob_IsKnownAndOff()
    {
        Assert.True(NightLightBlob.IsKnown(RealOff));
        Assert.False(NightLightBlob.IsOn(RealOff));
    }

    [Fact]
    public void Write_StampsCurrentUnixTime()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_123);
        var on = NightLightBlob.WithState(RealOff, true, now)!;
        Assert.True(NightLightBlob.IsOn(on));
        Assert.Equal(1_800_000_123, Varint(on, 10, 5));
        Assert.Equal(RealOff[15..18], on[15..18]); // header after the timestamp untouched
    }
}
