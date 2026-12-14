using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlassNotch.Core.Settings;
using GlassNotch.Services;

namespace GlassNotch.Notch.Tabs;

/// <summary>Settings tab: every change is applied at once and saved to settings.json.</summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly SettingsStore _store;
    private readonly StartupService _startup;
    private readonly ClipboardService _clipboard;
    private readonly BannerService _banners;
    private bool _loading;

    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private string? _startupError;
    [ObservableProperty] private bool _hideBanners;
    [ObservableProperty] private bool _volumeOsd;

    [ObservableProperty] private double _clipboardLimit;
    [ObservableProperty] private int _clipboardCount;

    public int ClipboardLimitMin => SettingsRules.ClipboardLimitMin;
    public int ClipboardLimitMax => SettingsRules.ClipboardLimitMax;
    public int ClipboardLimitStep => SettingsRules.ClipboardLimitStep;

    /// <summary>One shortcut row: what it does, its keys, and whether another app already owns it.</summary>
    public sealed record HotkeyRow(string Name, string Keys, bool Available);

    public IReadOnlyList<HotkeyRow> HotkeyRows { get; }

    public SettingsViewModel(AppSettings settings, SettingsStore store, StartupService startup, ClipboardService clipboard,
        HotkeyService? hotkeys, BannerService banners)
    {
        _settings = settings;
        _store = store;
        _startup = startup;
        _clipboard = clipboard;
        _banners = banners;
        HotkeyRows = GlassNotch.Core.Settings.Hotkeys.Defaults
            .Select(h => new HotkeyRow(NameOf(h.Action), h.Display, hotkeys?.IsAvailable(h) == true)).ToList();
        _disarm.Tick += (_, _) => { _disarm.Stop(); ClearArmed = false; };
        _clipboard.History.Changed += () => ClipboardCount = _clipboard.History.Items.Count(i => !i.Pinned);
        Refresh();
    }

    /// <summary>Re-reads state that can change outside the app (the Run key, the history size).</summary>
    public void Refresh()
    {
        _loading = true;
        StartWithWindows = _startup.IsEnabled;
        HideBanners = _banners.IsActive;
        VolumeOsd = _settings.VolumeOsd;
        StartupError = null;
        ClipboardLimit = SettingsRules.ClipboardLimit(_settings.ClipboardLimit);
        ClipboardCount = _clipboard.History.Items.Count(i => !i.Pinned);
        _loading = false;
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (_loading) return;
        if (!_startup.Set(value))
        {
            StartupError = "Windows başlangıç kaydı değiştirilemedi.";
            _loading = true;
            StartWithWindows = _startup.IsEnabled;
            _loading = false;
            return;
        }
        StartupError = null;
    }

    partial void OnHideBannersChanged(bool value)
    {
        if (_loading) return;
        _banners.SetActive(value);
        _settings.HideWindowsBanners = value;
        Save();
    }

    /// <summary>Read by the volume key hook on every press, so it takes effect at once.</summary>
    partial void OnVolumeOsdChanged(bool value)
    {
        if (_loading) return;
        _settings.VolumeOsd = value;
        Save();
    }

    partial void OnClipboardLimitChanged(double value)
    {
        if (_loading) return;
        var limit = SettingsRules.ClipboardLimit((int)value);
        if (limit == _settings.ClipboardLimit) return;
        _settings.ClipboardLimit = limit;
        _clipboard.History.Limit = limit;
        Save();
    }

    [ObservableProperty] private bool _clearArmed;
    private readonly System.Windows.Threading.DispatcherTimer _disarm = new() { Interval = TimeSpan.FromSeconds(3) };

    /// <summary>First click arms, second click within 3 s clears: the history cannot be brought back.</summary>
    [RelayCommand]
    private void ClearClipboard()
    {
        _disarm.Stop();
        if (!ClearArmed) { ClearArmed = true; _disarm.Start(); return; }
        ClearArmed = false;
        _clipboard.History.ClearUnpinned();
    }

    private static string NameOf(HotkeyAction action) => action switch
    {
        HotkeyAction.ToggleNotch => "Notch'u aç/kapat",
        HotkeyAction.ToggleMic => "Mikrofonu sustur/aç",
        _ => action.ToString(),
    };

    private void Save()
    {
        try { _store.Save(_settings); }
        catch (Exception ex) { Log.Error("settings.save", ex); }
    }
}
