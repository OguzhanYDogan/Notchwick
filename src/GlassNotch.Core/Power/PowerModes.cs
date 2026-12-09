namespace GlassNotch.Core.Power;

public enum PowerMode { BestEfficiency, Balanced, BestPerformance }

/// <summary>Windows 10/11 power-mode overlay scheme GUIDs (Settings &gt; Power &gt; Power mode).</summary>
public static class PowerModes
{
    private static readonly Guid Efficiency = Guid.Parse("961cc777-2547-4f9d-8174-7d86181b8a7a");
    private static readonly Guid Performance = Guid.Parse("ded574b5-45a0-4f42-8737-46345c09c238");

    public static Guid ToGuid(PowerMode mode) => mode switch
    {
        PowerMode.BestEfficiency => Efficiency,
        PowerMode.BestPerformance => Performance,
        _ => Guid.Empty,
    };

    public static PowerMode FromGuid(Guid g) =>
        g == Efficiency ? PowerMode.BestEfficiency
        : g == Performance ? PowerMode.BestPerformance
        : PowerMode.Balanced;
}
