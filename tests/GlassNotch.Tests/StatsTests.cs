using GlassNotch.Core.Stats;

namespace GlassNotch.Tests;

public class StatsTests
{
    [Fact]
    public void RingBuffer_OverCapacity_DropsOldest()
    {
        var b = new RingBuffer<int>(3);
        foreach (var i in new[] { 1, 2, 3, 4 }) b.Push(i);
        Assert.Equal([2, 3, 4], b.Snapshot());
    }

    [Fact]
    public void RingBuffer_UnderCapacity_KeepsOrder()
    {
        var b = new RingBuffer<int>(3);
        b.Push(7); b.Push(8);
        Assert.Equal([7, 8], b.Snapshot());
    }

    // kernel time includes idle time
    [Fact]
    public void Cpu_HalfBusy_Is50() => Assert.Equal(50, CpuUsage.Percent(0, 0, 0, idle1: 50, kernel1: 60, user1: 40), 6);

    [Fact]
    public void Cpu_FullyIdle_IsZero() => Assert.Equal(0, CpuUsage.Percent(100, 100, 0, 200, 200, 0), 6);

    [Fact]
    public void Cpu_NoElapsed_IsZero() => Assert.Equal(0, CpuUsage.Percent(5, 5, 5, 5, 5, 5));

    [Fact]
    public void Gpu_SumsSameEngineAcrossProcesses() => Assert.Equal(50, GpuUsage.Percent(
    [
        ("pid_100_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 20),
        ("pid_200_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 30),
    ]), 6);

    [Fact]
    public void Gpu_TakesMaxEngine() => Assert.Equal(70, GpuUsage.Percent(
    [
        ("pid_100_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 40),
        ("pid_100_luid_0x0_0x1_phys_0_eng_4_engtype_VideoDecode", 70),
    ]), 6);

    [Fact]
    public void Gpu_ClampsTo100() => Assert.Equal(100, GpuUsage.Percent(
    [
        ("pid_1_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 80),
        ("pid_2_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 70),
    ]));

    [Fact]
    public void Gpu_NoSamples_IsZero() => Assert.Equal(0, GpuUsage.Percent([]));

    [Fact]
    public void Gpu_SeparatesAdapters() => Assert.Equal(60, GpuUsage.Percent(
    [
        ("pid_1_luid_0x0_0xA_phys_0_eng_0_engtype_3D", 60),
        ("pid_2_luid_0x0_0xB_phys_0_eng_0_engtype_3D", 30),
    ]), 6);
}
