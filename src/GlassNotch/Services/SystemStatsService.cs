using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using GlassNotch.Core.Stats;

namespace GlassNotch.Services;

/// <summary>Gpu is null when the "GPU Engine" counters are unavailable.</summary>
public record StatsSample(double Cpu, double? Gpu, double RamPercent, double RamUsedGb, double RamTotalGb);

/// <summary>
/// Samples CPU / GPU / RAM once a second while started. CPU and RAM come from cheap Win32 calls;
/// GPU reads the whole "GPU Engine" category on a worker thread and uses the latest finished result.
/// </summary>
public sealed class SystemStatsService
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private ulong _idle, _kernel, _user;
    private bool _haveCpu;
    private Dictionary<string, CounterSample>? _gpuPrev;
    private double? _gpu;
    private bool _gpuAvailable = true, _gpuBusy;

    public event Action<StatsSample>? Sampled;
    public bool IsRunning => _timer.IsEnabled;

    public SystemStatsService() => _timer.Tick += (_, _) => Tick();

    public void Start()
    {
        if (_timer.IsEnabled) return;
        _haveCpu = false;
        _gpuPrev = null;
        Tick();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    /// <summary>One synchronous sample (CPU needs two readings, so this waits briefly). Used by --diag.</summary>
    public StatsSample SampleNow()
    {
        _haveCpu = false; _gpuPrev = null;
        ReadCpu(); ReadGpu();
        Thread.Sleep(1000);
        var cpu = ReadCpu(); ReadGpu();
        return Build(cpu);
    }

    private void Tick()
    {
        var cpu = ReadCpu();
        if (_gpuAvailable && !_gpuBusy)
        {
            _gpuBusy = true;
            Task.Run(ReadGpu).ContinueWith(_ => _gpuBusy = false);
        }
        if (_haveCpu) Sampled?.Invoke(Build(cpu));
    }

    private StatsSample Build(double cpu)
    {
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref mem);
        const double gb = 1024d * 1024 * 1024;
        var total = mem.ullTotalPhys / gb;
        var used = (mem.ullTotalPhys - mem.ullAvailPhys) / gb;
        return new StatsSample(cpu, _gpuAvailable ? _gpu : null, mem.dwMemoryLoad, used, total);
    }

    private double ReadCpu()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return 0;
        double pct = _haveCpu ? CpuUsage.Percent(_idle, _kernel, _user, idle, kernel, user) : 0;
        (_idle, _kernel, _user, _haveCpu) = (idle, kernel, user, true);
        return pct;
    }

    private void ReadGpu()
    {
        try
        {
            if (!PerformanceCounterCategory.Exists("GPU Engine")) { _gpuAvailable = false; return; }
            var data = new PerformanceCounterCategory("GPU Engine").ReadCategory()["Utilization Percentage"];
            if (data == null) { _gpuAvailable = false; return; }
            var now = new Dictionary<string, CounterSample>();
            foreach (InstanceData d in data.Values) now[d.InstanceName] = d.Sample;
            if (_gpuPrev != null)
            {
                var samples = new List<(string, double)>();
                foreach (var (name, cur) in now)
                    if (_gpuPrev.TryGetValue(name, out var prev))
                        samples.Add((name, CounterSample.Calculate(prev, cur)));
                _gpu = GpuUsage.Percent(samples);
            }
            _gpuPrev = now;
        }
        catch (Exception e)
        {
            _gpuAvailable = false;
            Log.Error("gpu", e);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
            ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
}
