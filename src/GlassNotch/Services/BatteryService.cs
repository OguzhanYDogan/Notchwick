using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace GlassNotch.Services;

public record BatteryState(int Percent, bool Charging, bool HasBattery);

/// <summary>Battery level, refreshed every 30 s while started.</summary>
public sealed class BatteryService
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(30) };

    public event Action<BatteryState>? Changed;
    public BatteryState Current => Read();

    public BatteryService() => _timer.Tick += (_, _) => Changed?.Invoke(Read());

    public void Start() { Changed?.Invoke(Read()); _timer.Start(); }
    public void Stop() => _timer.Stop();

    public static BatteryState Read()
    {
        var s = Forms.SystemInformation.PowerStatus;
        var has = !s.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.NoSystemBattery)
                  && !s.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.Unknown);
        var pct = (int)Math.Round(Math.Clamp(s.BatteryLifePercent, 0f, 1f) * 100);
        return new BatteryState(pct, s.PowerLineStatus == Forms.PowerLineStatus.Online, has);
    }
}
