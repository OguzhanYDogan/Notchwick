using System.Management;

namespace GlassNotch.Services;

/// <summary>Built-in display brightness via WMI (laptop panels). External monitors are not supported.</summary>
public sealed class BrightnessService
{
    private const string Scope = @"root\wmi";

    public bool IsSupported { get; }

    public BrightnessService()
    {
        try { IsSupported = Query("WmiMonitorBrightness").Count > 0; }
        catch { IsSupported = false; }
    }

    public int Get()
    {
        if (!IsSupported) return 0;
        try
        {
            foreach (ManagementObject o in Query("WmiMonitorBrightness"))
                using (o) return Convert.ToInt32(o["CurrentBrightness"]);
        }
        catch (Exception e) { Log.Error("brightness.get", e); }
        return 0;
    }

    public void Set(int level)
    {
        if (!IsSupported) return;
        level = Math.Clamp(level, 0, 100);
        try
        {
            foreach (ManagementObject o in Query("WmiMonitorBrightnessMethods"))
                using (o) o.InvokeMethod("WmiSetBrightness", [1u, (byte)level]);
        }
        catch (Exception e) { Log.Error("brightness.set", e); }
    }

    private static ManagementObjectCollection Query(string cls) =>
        new ManagementObjectSearcher(Scope, "SELECT * FROM " + cls).Get();
}
