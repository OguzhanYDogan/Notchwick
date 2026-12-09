using System.Text.RegularExpressions;

namespace GlassNotch.Core.Stats;

public static partial class GpuUsage
{
    [GeneratedRegex(@"luid_(?<luid>0x[0-9a-fA-F]+_0x[0-9a-fA-F]+).*engtype_(?<eng>.+)$")]
    private static partial Regex InstanceName();

    /// <summary>
    /// GPU % the way Task Manager shows it: "GPU Engine" utilization summed per (adapter, engine type)
    /// across processes, then the busiest engine wins. Clamped to 100.
    /// </summary>
    public static double Percent(IEnumerable<(string instance, double value)> samples)
    {
        var totals = new Dictionary<string, double>();
        foreach (var (instance, value) in samples)
        {
            var m = InstanceName().Match(instance);
            var key = m.Success ? m.Groups["luid"].Value + "|" + m.Groups["eng"].Value : instance;
            totals[key] = totals.GetValueOrDefault(key) + value;
        }
        return totals.Count == 0 ? 0 : Math.Min(100, totals.Values.Max());
    }
}
