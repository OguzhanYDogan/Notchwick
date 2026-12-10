using GlassNotch.Core.Settings;
using Microsoft.Win32;

namespace GlassNotch.Services;

/// <summary>Start at sign-in via the per-user Run key. The registry is the source of truth, not settings.json.</summary>
public sealed class StartupService
{
    private readonly string _exePath = Environment.ProcessPath ?? "";

    public bool IsEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(StartupEntry.RunKey);
                return StartupEntry.PointsTo(key?.GetValue(StartupEntry.ValueName) as string, _exePath);
            }
            catch (Exception ex) { Log.Error("startup.read", ex); return false; }
        }
    }

    /// <summary>Returns false if the change could not be written.</summary>
    public bool Set(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(StartupEntry.RunKey);
            if (enabled) key.SetValue(StartupEntry.ValueName, StartupEntry.Command(_exePath));
            else key.DeleteValue(StartupEntry.ValueName, throwOnMissingValue: false);
            return IsEnabled == enabled;
        }
        catch (Exception ex) { Log.Error("startup.write", ex); return false; }
    }
}
