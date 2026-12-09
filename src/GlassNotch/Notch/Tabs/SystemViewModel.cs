using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using GlassNotch.Core.Stats;
using GlassNotch.Services;

namespace GlassNotch.Notch.Tabs;

public partial class SystemViewModel : ObservableObject
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private readonly RingBuffer<double> _cpu = new(60), _gpu = new(60), _ram = new(60);

    [ObservableProperty] private string _cpuText = "—";
    [ObservableProperty] private string _gpuText = "—";
    [ObservableProperty] private string _ramText = "—";
    [ObservableProperty] private string _ramDetail = "";
    [ObservableProperty] private IReadOnlyList<double> _cpuHistory = [];
    [ObservableProperty] private IReadOnlyList<double> _gpuHistory = [];
    [ObservableProperty] private IReadOnlyList<double> _ramHistory = [];

    public SystemViewModel(SystemStatsService stats) => stats.Sampled += Apply;

    private void Apply(StatsSample s)
    {
        _cpu.Push(s.Cpu); CpuHistory = _cpu.Snapshot(); CpuText = Pct(s.Cpu);
        if (s.Gpu is { } g) { _gpu.Push(g); GpuHistory = _gpu.Snapshot(); GpuText = Pct(g); }
        else GpuText = "—";
        _ram.Push(s.RamPercent); RamHistory = _ram.Snapshot(); RamText = Pct(s.RamPercent);
        RamDetail = string.Format(Tr, "{0:0.0} / {1:0} GB", s.RamUsedGb, Math.Round(s.RamTotalGb));
    }

    private static string Pct(double v) => "%" + Math.Round(v).ToString(Tr);
}
