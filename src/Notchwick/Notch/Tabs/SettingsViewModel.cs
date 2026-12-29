using System.Diagnostics;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Core.Settings;
using Notchwick.Core.Themes;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

/// <summary>Settings tab: every change is applied at once and saved to settings.json.</summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly SettingsStore _store;
    private readonly StartupService _startup;
    private readonly ClipboardService _clipboard;
    private readonly BannerService _banners;
    private readonly TaskbarTintService? _taskbar;
    private readonly UpdateService? _updates;
    private bool _loading;

    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private string? _startupError;
    [ObservableProperty] private bool _hideBanners;
    [ObservableProperty] private bool _volumeOsd;
    [ObservableProperty] private bool _tintTaskbar;
    [ObservableProperty] private bool _glassRefraction;

    [ObservableProperty] private string _soundName = "";
    /// <summary>Plays one phrase of the chosen alarm sound.</summary>
    public event Action? SoundChosen;

    /// <summary>Raised after the glass switch is changed and saved.</summary>
    public event Action? GlassRefractionChanged;

    [ObservableProperty] private double _clipboardLimit;
    [ObservableProperty] private int _clipboardCount;

    public int ClipboardLimitMin => SettingsRules.ClipboardLimitMin;
    public int ClipboardLimitMax => SettingsRules.ClipboardLimitMax;
    public int ClipboardLimitStep => SettingsRules.ClipboardLimitStep;

    /// <summary>One shortcut row: what it does, its keys, and whether another app already owns it.</summary>
    public sealed record HotkeyRow(string Name, string Keys, bool Available);

    public IReadOnlyList<HotkeyRow> HotkeyRows { get; }

    /// <summary>One theme in the picker: its own background and text colours, whatever theme is on.</summary>
    public sealed partial class ThemeOption(ThemePalette palette) : ObservableObject
    {
        public string Key => palette.Key;
        public string Name => palette.Name;
        public Brush Background { get; } = new SolidColorBrush(ThemeService.ToColor(palette.Background));
        public Brush Text { get; } = new SolidColorBrush(ThemeService.ToColor(palette.Text));
        [ObservableProperty] private bool _isSelected;
    }

    public IReadOnlyList<ThemeOption> Themes { get; } = ThemeCatalog.All.Select(t => new ThemeOption(t)).ToList();
    [ObservableProperty] private string _themeName = "";

    public SettingsViewModel(AppSettings settings, SettingsStore store, StartupService startup, ClipboardService clipboard,
        HotkeyService? hotkeys, BannerService banners, TaskbarTintService? taskbar, UpdateService? updates = null)
    {
        _settings = settings;
        _store = store;
        _startup = startup;
        _clipboard = clipboard;
        _banners = banners;
        _taskbar = taskbar;
        _updates = updates;
        if (updates != null) updates.Changed += ShowUpdate;
        HotkeyRows = Notchwick.Core.Settings.Hotkeys.Defaults
            .Select(h => new HotkeyRow(NameOf(h.Action), h.Display, hotkeys?.IsAvailable(h) == true)).ToList();
        _disarm.Tick += (_, _) => { _disarm.Stop(); ClearArmed = false; };
        _clipboard.History.Changed += () => ClipboardCount = _clipboard.History.Items.Count(i => !i.Pinned);
        Refresh();
    }

    /// <summary>Re-reads state that can change outside the app (the Run key, the history size).</summary>
    public void Refresh()
    {
        _loading = true;
        ShowTheme();
        StartWithWindows = _startup.IsEnabled;
        HideBanners = _banners.IsActive;
        VolumeOsd = _settings.VolumeOsd;
        TintTaskbar = _settings.TintTaskbar;
        GlassRefraction = _settings.GlassRefraction;
        SoundName = Notchwick.Core.Clocks.AlarmSound.Find(_settings.AlarmSound).Name;
        StartupError = null;
        CheckForUpdates = _settings.CheckForUpdates;
        ShowUpdate();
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

    partial void OnTintTaskbarChanged(bool value)
    {
        if (_loading) return;
        _taskbar?.SetEnabled(value);
        _settings.TintTaskbar = value;
        Save();
    }

    /// <summary>One button for three sounds: each press goes to the next and lets it be heard.</summary>
    [RelayCommand]
    private void NextSound()
    {
        var all = Notchwick.Core.Clocks.AlarmSound.All.ToList();
        var next = all[(all.IndexOf(Notchwick.Core.Clocks.AlarmSound.Find(_settings.AlarmSound)) + 1) % all.Count];
        (_settings.AlarmSound, SoundName) = (next.Key, next.Name);
        Save();
        SoundChosen?.Invoke();
    }

    partial void OnGlassRefractionChanged(bool value)
    {
        if (_loading) return;
        _settings.GlassRefraction = value;
        Save();
        GlassRefractionChanged?.Invoke();
    }

    // ---- the version, on the back of the first card ----

    [ObservableProperty] private bool _isVersionOpen;
    [ObservableProperty] private bool _checkForUpdates;
    [ObservableProperty] private bool _hasUpdate;
    [ObservableProperty] private bool _canCheck;
    /// <summary>On the button: "v1.5.0", or "1.6.0 çıktı".</summary>
    [ObservableProperty] private string _versionLabel = "";
    [ObservableProperty] private string _versionTitle = "";
    [ObservableProperty] private string _versionStatus = "";
    [ObservableProperty] private IReadOnlyList<string> _versionNotes = [];

    private void ShowUpdate()
    {
        var newer = _updates?.Newer;
        HasUpdate = newer != null;
        VersionLabel = newer != null ? $"{newer.Version} çıktı" : "v" + AppInfo.Version;
        VersionTitle = "Notchwick " + (newer?.Version ?? AppInfo.Version);
        VersionNotes = newer?.Notes ?? [];
        CanCheck = newer == null && _settings.CheckForUpdates && _updates?.IsChecking == false;
        VersionStatus = newer != null ? $"Sizdeki sürüm {AppInfo.Version}"
            : !_settings.CheckForUpdates ? "Yeni sürümlere bakılmıyor."
            : _updates?.IsChecking == true ? "Bakılıyor…"
            : _updates?.Failed == true ? "Bakılamadı. İnternet bağlantınızı kontrol edin."
            : _updates?.CheckedAt is { } at ? $"Güncel. {(at.Date == DateTime.Today ? "Bugün" : at.ToString("d MMMM", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")))} {at:HH\\:mm} itibarıyla."
            : "Henüz bakılmadı.";
    }

    [RelayCommand] private void ShowVersion() => IsVersionOpen = true;
    [RelayCommand] private void HideVersion() => IsVersionOpen = false;
    [RelayCommand] private void CheckNow() => _ = _updates?.CheckAsync();

    partial void OnCheckForUpdatesChanged(bool value)
    {
        if (_loading) return;
        _settings.CheckForUpdates = value;
        Save();
        _updates?.SettingChanged();
    }

    [RelayCommand] private void OpenRepository() => OpenPage(AppInfo.RepositoryUrl);
    [RelayCommand] private void OpenDownload() => OpenPage(AppInfo.DownloadUrl);

    private static void OpenPage(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Log.Error("settings.page", ex); }
    }

    [RelayCommand]
    private void PickTheme(ThemeOption option)
    {
        if (option.Key == ThemeService.Current.Key) return;
        ThemeService.Apply(option.Key);
        _settings.Theme = option.Key;
        ShowTheme();
        Save();
    }

    private void ShowTheme()
    {
        foreach (var t in Themes) t.IsSelected = t.Key == ThemeService.Current.Key;
        ThemeName = ThemeService.Current.Name;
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
