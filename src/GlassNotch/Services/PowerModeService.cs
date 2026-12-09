using System.Runtime.InteropServices;
using GlassNotch.Core.Power;

namespace GlassNotch.Services;

/// <summary>Windows power mode (Best power efficiency / Balanced / Best performance) via powrprof overlay schemes.</summary>
public sealed class PowerModeService
{
    public PowerMode Get() =>
        PowerGetEffectiveOverlayScheme(out var g) == 0 ? PowerModes.FromGuid(g) : PowerMode.Balanced;

    public void Set(PowerMode mode)
    {
        var hr = PowerSetActiveOverlayScheme(PowerModes.ToGuid(mode));
        if (hr != 0) Log.Error("power.set", new InvalidOperationException($"PowerSetActiveOverlayScheme={hr}"));
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetEffectiveOverlayScheme(out Guid scheme);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveOverlayScheme(Guid scheme);
}
