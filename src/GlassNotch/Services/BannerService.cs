using System.IO;
using System.Windows.Threading;
using GlassNotch.Core.Notifications;
using Microsoft.Win32;

namespace GlassNotch.Services;

/// <summary>
/// "Hide Windows banners": turns off each app's "Show notification banners" (value ShowBanner = 0) while
/// GlassNotch runs, so toasts go only to the Action Center, where the notch picks them up. The original
/// values are saved first and put back when the option is turned off, when GlassNotch exits, and at the
/// next start after a crash.
/// </summary>
public sealed class BannerService : IDisposable
{
    private const string SettingsKey = @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings";
    private const string ShowBanner = "ShowBanner", ShowInActionCenter = "ShowInActionCenter";

    private readonly BannerBackupStore _backup = new(Path.Combine(Log.Folder, "banner-backup.json"));
    // Apps that notify for the first time get their settings key then: pick them up while active.
    private readonly DispatcherTimer _rescan = new() { Interval = TimeSpan.FromMinutes(1) };

    public bool IsActive { get; private set; }

    public BannerService() => _rescan.Tick += (_, _) => Apply();

    /// <summary>Called at start-up: undoes a hide left behind by a crash.</summary>
    public void RecoverIfNeeded()
    {
        if (_backup.Load() != null) Restore();
    }

    public void SetActive(bool active)
    {
        if (active) { IsActive = true; Apply(); _rescan.Start(); }
        else { _rescan.Stop(); IsActive = false; Restore(); }
    }

    private void Apply()
    {
        try
        {
            var plan = BannerPlan.Hide(ReadApps(), _backup.Load() ?? new Dictionary<string, int?>());
            if (plan.ToHide.Count == 0) return;
            _backup.Save(plan.Backup); // before any change, so it can always be undone
            foreach (var app in plan.ToHide)
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"{SettingsKey}\{app}", writable: true);
                key?.SetValue(ShowBanner, 0, RegistryValueKind.DWord);
            }
        }
        catch (Exception ex) { Log.Error("banners.apply", ex); }
    }

    private void Restore()
    {
        try
        {
            var backup = _backup.Load();
            if (backup == null) return;
            foreach (var step in BannerPlan.Restore(backup, ReadApps()))
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"{SettingsKey}\{step.AppKey}", writable: true);
                if (key == null) continue;
                if (step.Value is { } v) key.SetValue(ShowBanner, v, RegistryValueKind.DWord);
                else key.DeleteValue(ShowBanner, throwOnMissingValue: false);
            }
            _backup.Delete();
        }
        catch (Exception ex) { Log.Error("banners.restore", ex); }
    }

    /// <summary>
    /// Every app key, including nested ones: an app id with backslashes (e.g. PowerShell's) is stored as a
    /// key path. A key counts as an app when it holds values.
    /// </summary>
    public static List<AppBannerState> ReadApps()
    {
        var apps = new List<AppBannerState>();
        using var root = Registry.CurrentUser.OpenSubKey(SettingsKey);
        if (root == null) return apps;
        void Walk(RegistryKey key, string path)
        {
            foreach (var name in key.GetSubKeyNames())
            {
                using var sub = key.OpenSubKey(name);
                if (sub == null) continue;
                var subPath = path.Length == 0 ? name : $@"{path}\{name}";
                if (sub.ValueCount > 0)
                    apps.Add(new AppBannerState(subPath, sub.GetValue(ShowBanner) as int?, sub.GetValue(ShowInActionCenter) as int?));
                Walk(sub, subPath);
            }
        }
        Walk(root, "");
        return apps;
    }

    public void Dispose()
    {
        _rescan.Stop();
        if (IsActive) Restore(); // banners come back whenever GlassNotch is not running
    }
}
