using GlassNotch.Core.Audio;

namespace GlassNotch.Tests;

public class AudioDeviceListTests
{
    private static AudioDevice Out(string id, string name) => new(id, name, false, false);
    private static AudioDevice In(string id, string name) => new(id, name, true, false);

    [Fact]
    public void Replace_SplitsInputsAndOutputs()
    {
        var list = new AudioDeviceList();
        list.Replace([Out("o1", "Hoparlör"), In("i1", "Mikrofon")], null, null);
        Assert.Equal("o1", Assert.Single(list.Outputs).Id);
        Assert.Equal("i1", Assert.Single(list.Inputs).Id);
    }

    [Fact]
    public void Replace_MarksDefault()
    {
        var list = new AudioDeviceList();
        list.Replace([Out("o1", "A"), Out("o2", "B"), In("i1", "M")], "o2", "i1");
        Assert.False(list.Outputs.Single(d => d.Id == "o1").IsDefault);
        Assert.True(list.Outputs.Single(d => d.Id == "o2").IsDefault);
        Assert.True(list.Inputs.Single().IsDefault);
    }

    [Fact]
    public void RemovedDevice_DropsFromList()
    {
        var list = new AudioDeviceList();
        list.Replace([Out("o1", "A"), Out("usb", "USB Kulaklık")], "usb", null);
        list.Replace([Out("o1", "A")], "o1", null);
        Assert.Equal("o1", Assert.Single(list.Outputs).Id);
    }

    [Fact]
    public void Outputs_SortedByName()
    {
        var list = new AudioDeviceList();
        list.Replace([Out("2", "Zil"), Out("1", "Ahize"), Out("3", "Kulaklık")], null, null);
        Assert.Equal(["Ahize", "Kulaklık", "Zil"], list.Outputs.Select(d => d.Name));
    }

    [Fact]
    public void Same_hardware_lines_up_in_both_columns()
    {
        var list = new AudioDeviceList();
        list.Replace(
        [
            Out("o1", "Kulaklık (G20 Pro)"), Out("o2", "Speakers (2- Realtek(R) Audio)"),
            In("i1", "Microphone (2- Realtek(R) Audio)"), In("i2", "Microphone (G20 Pro)"),
        ], null, null);
        Assert.Equal(["o2", "o1"], list.Outputs.Select(d => d.Id));
        Assert.Equal(["i1", "i2"], list.Inputs.Select(d => d.Id));
    }

    [Theory]
    [InlineData("Kulaklık (G20 Pro)", "G20 Pro")]
    [InlineData("Speakers (2- Realtek(R) Audio)", "2- Realtek(R) Audio")] // nested parentheses stay
    [InlineData("Hoparlör", "Hoparlör")]                                   // no hardware part: the whole name
    [InlineData("Mic (bad", "Mic (bad")]
    public void Hardware_is_the_part_in_parentheses(string name, string hardware)
        => Assert.Equal(hardware, AudioDeviceList.Hardware(name));

    [Fact]
    public void Same_hardware_falls_back_to_the_name()
    {
        var list = new AudioDeviceList();
        list.Replace([Out("2", "Speakers (Realtek)"), Out("1", "Kulaklık (Realtek)")], null, null);
        Assert.Equal(["1", "2"], list.Outputs.Select(d => d.Id));
    }
}
