namespace GlassNotch.Core.Stats;

public static class CpuUsage
{
    /// <summary>CPU busy % between two GetSystemTimes samples (kernel time includes idle time).</summary>
    public static double Percent(ulong idle0, ulong kernel0, ulong user0, ulong idle1, ulong kernel1, ulong user1)
    {
        double idle = idle1 - idle0;
        double total = (kernel1 - kernel0) + (user1 - user0);
        if (total <= 0) return 0;
        return Math.Clamp((total - idle) / total * 100, 0, 100);
    }
}
