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
