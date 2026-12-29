using System.IO;
using System.Windows;
using Notchwick.Core.Clipboard;
using Notchwick.Core.Settings;
using Notchwick.Notch;
using Notchwick.Notch.Tabs;
using Notchwick.Services;
using Forms = System.Windows.Forms;

namespace Notchwick;

public partial class App : Application
{
    private Mutex? _singleInstance, _legacyInstance;
    private QuitSignal? _quit;
    private Forms.NotifyIcon? _tray;

    public static SettingsStore SettingsStore { get; private set; } = null!;
    public static AppSettings Settings { get; private set; } = new();
    public static NotchWindow? Notch { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) => { Log.Error("dispatcher", args.Exception); args.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            Log.Error("domain", args.ExceptionObject as Exception);
            try { Banners?.Dispose(); } catch { /* undone at the next start anyway */ }
        };
        TaskScheduler.UnobservedTaskException += (_, args) => { Log.Error("task", args.Exception); args.SetObserved(); };

        if (e.Args is ["--diag", var diagFile])
        {
            RunDiagnostics(diagFile);
            Shutdown();
            return;
        }

        if (e.Args is ["--quit"])
        {
            var closed = false;
            try
            {
                closed = QuitSignal.Send();
                if (closed) new BannerService().RecoverIfNeeded(); // left behind by a crash; may be the last chance before removal
            }
            catch (Exception ex) { Log.Error("quit.send", ex); }
            Shutdown(closed ? 0 : 1);
            return;
        }

        _singleInstance = new Mutex(true, "Notchwick.SingleInstance", out var isNew);
        if (!isNew) { Shutdown(); return; }
        // A copy from before the rename must not run beside this one: both would use the same data.
        _legacyInstance = new Mutex(true, "GlassNotch.SingleInstance", out var noLegacy);
        if (!noLegacy) { Shutdown(); return; }

        try { _quit = new QuitSignal(() => Dispatcher.BeginInvoke(ExitApp)); }
        catch (Exception ex) { Log.Error("quit.listen", ex); }

        Log.MigrateFolder();
        var startup = new StartupService();
        startup.MigrateLegacy();
        SettingsStore = new SettingsStore(Path.Combine(Log.Folder, "settings.json"));
        Settings = SettingsStore.Load();
        ThemeService.Apply(Settings.Theme); // before any window: they all take their colours from it
        var vm = new NotchViewModel();

        Media = new MediaService();
        _mediaVm = new MediaViewModel(Media, new AppVolumeService());
        // The collapsed pill shows a call before music, and neither while its own window is in front.
        MediaOnScreen = new MediaOnScreenService(Media);
        MediaOnScreen.Changed += () => UpdateMiniMode(vm);
        Media.Changed += (state, cover) =>
        {
            vm.MiniCover = cover;
            MediaOnScreen.Refresh(); // raises Changed only when something changed: update anyway
            UpdateMiniMode(vm);
        };
        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(NotchViewModel.IsExpanded)) OnExpandedChanged(vm.IsExpanded);
            if (args.PropertyName is nameof(NotchViewModel.IsExpanded) or nameof(NotchViewModel.SelectedTab))
            {
                UpdateStatsActive(vm);
                HoldForDrawer(vm);
            }
        };
        _ = Media.StartAsync();

        Clipboard = new ClipboardService(new ClipboardStore(Log.Folder), Settings.ClipboardLimit);
        _clipboardVm = new ClipboardViewModel(Clipboard);
        Drawer = new DrawerViewModel();
        Drawer.PropertyChanged += (_, args) => { if (args.PropertyName == nameof(DrawerViewModel.Phase)) HoldForDrawer(vm); };
        Drawer.Finished += OnDrawerFinished;
        Clocks = new ClockService(new Notchwick.Core.Clocks.ClockStore(Log.Folder), Settings, () => Meetings?.Current != null);
        _timeVm = new TimeViewModel(Clocks);
        Events = new EventService(new Notchwick.Core.Calendar.EventStore(Log.Folder), Clocks.Announce);
        _calendarVm = new CalendarViewModel(Events);
        try { Hotkeys = new HotkeyService(Notchwick.Core.Settings.Hotkeys.Defaults); }
        catch (Exception ex) { Log.Error("hotkeys.init", ex); }
        Banners = new BannerService();
        Banners.RecoverIfNeeded();
        if (Settings.HideWindowsBanners) Banners.SetActive(true);
        try { TaskbarTint = new TaskbarTintService(Settings.TintTaskbar, new WindowsModeService(Log.Folder)); }
        catch (Exception ex) { Log.Error("taskbar.init", ex); }
        Updates = new UpdateService(new Notchwick.Core.Updates.UpdateStore(Log.Folder), Settings);
        _settingsVm = new SettingsViewModel(Settings, SettingsStore, startup, Clipboard, Hotkeys, Banners, TaskbarTint, Updates);

        try
        {
            Audio = new AudioDeviceService();
            _audioVm = new AudioViewModel(Audio);
            Audio.Changed += () => vm.IsMicMuted = Audio.MicMuted;
            vm.IsMicMuted = Audio.MicMuted;
        }
        catch (Exception ex) { Log.Error("audio.init", ex); }

        // Calls: a meeting app with an open microphone (see MeetingService).
        try
        {
            TeamsMic = new TeamsMicService();
            TeamsMic.Changed += () => vm.IsMeetingMuted = TeamsMic.IsMuted;
            Meetings = new MeetingService();
            Meetings.Changed += () => OnMeetingChanged(vm);
            OnMeetingChanged(vm); // a call already going on at start-up
        }
        catch (Exception ex) { Log.Error("meeting.init", ex); }

        Stats = new SystemStatsService();
        _systemVm = new SystemViewModel(Stats);

        _controlsVm = new ControlsViewModel(new BrightnessService(), new RadioService(), new PowerModeService(),
            new NightLightService(), new BatteryService(), Audio);

        Notch = new NotchWindow(vm, CreateTab) { RefractsDesktop = Settings.GlassRefraction };
        _settingsVm.SoundChosen += () => Clocks?.PlaySample();
        _settingsVm.GlassRefractionChanged += () => { if (Notch != null) Notch.RefractsDesktop = Settings.GlassRefraction; };
        Notch.FilesOver += over => Drawer.IsOver = over && Drawer.CanDrop;
        Notch.CanDrop = () => Drawer.CanDrop;
        Notch.FilesDropped += Drawer.Drop;
        Notch.Closed += (_, _) => ExitApp(); // asked to close from outside, e.g. by an installer
        Notch.Show();
        Hotkeys?.On(Notchwick.Core.Settings.HotkeyAction.ToggleNotch, () => Notch?.Toggle());
        Hotkeys?.On(Notchwick.Core.Settings.HotkeyAction.ToggleMic, () => Audio?.ToggleMic());

        try
        {
            Fullscreen = new FullscreenService();
            Fullscreen.Changed += full => Notch?.SetSuppressed(full);
            Notch.SetSuppressed(Fullscreen.IsFullscreen);
        }
        catch (Exception ex) { Log.Error("fullscreen.init", ex); }

        // Volume keys: the notch shows the level instead of the Windows indicator (see VolumeKeyHook).
        VolumeKeys = new VolumeKeyHook(() => Notchwick.Core.Media.VolumeKeys.Intercepts(
            Settings.VolumeOsd, Fullscreen?.IsFullscreen == true, Audio?.HasOutput == true));
        VolumeKeys.Pressed += OnVolumeKey;

        Notifications = new NotificationService();
        _notificationsVm = new NotificationsViewModel(Notifications);
        Notifications.Arrived += n => Notch?.ShowNotification(n);
        Notifications.Start();
        CreateTray();

        // Last: what was missed while Notchwick was closed is told at once.
        Clocks.AnnouncementChanged += () => Notch?.ShowAnnouncement(Clocks.Current);
        Clocks.Changed += ShowMini;
        Clocks.Ticked += ShowMini;
        Events.Changed += ShowMini;
        ThemeService.Changed += ShowMini; // an event's dot has a colour of its own
        Notch.Answered += Clocks.Reply;
        ShowMini();
        Clocks.Start();
        Events.Start();

        void ShowUpdate() => Notch?.MarkSettings(Updates?.Newer != null);
        Updates.Changed += ShowUpdate;
        ShowUpdate();
        Updates.Start();
    }

    /// <summary>A running clock comes before an event that is about to start.</summary>
    private static void ShowMini() => Notch?.ShowClock(Clocks?.Mini() ?? Events?.Mini());

    /// <summary>The hand is on the phone, not on the mouse: the notch stays open for as long as there is something to see.</summary>
    private static void HoldForDrawer(NotchViewModel vm)
    {
        if (!vm.IsExpanded || vm.SelectedTab != NotchTab.Drawer || Drawer is not { } drawer) return;
        if (drawer.Phase == DrawerPhase.Code) Notch?.HoldOpen(TimeSpan.FromMinutes(11));
        else if (drawer.Phase == DrawerPhase.Sending) Notch?.HoldOpen(TimeSpan.Zero, untilVisited: true);
        else if (drawer.Phase is DrawerPhase.Done or DrawerPhase.Failed) Notch?.HoldOpen(TimeSpan.FromSeconds(6));
    }

    /// <summary>Tells it with a banner when the drawer is not on screen.</summary>
    private static void OnDrawerFinished(string text)
    {
        if (Drawer?.IsWatched == true) return;
        Notch?.ShowNotification(new NotificationInfo(0, "Dosya çekmecesi", text, "Telefonunuzun İndirilenler klasöründe", null, DateTimeOffset.Now));
    }

    private void OnVolumeKey(Notchwick.Core.Media.VolumeKey key)
    {
        if (Audio is not { HasOutput: true } audio) return;
        var (level, muted) = Notchwick.Core.Media.VolumeKeys.Apply(
            (int)Math.Round(audio.OutputVolume * 100), audio.OutputMuted, key);
        audio.OutputVolume = level / 100f;
        audio.OutputMuted = muted;
        Notch?.ShowVolume(level, muted);
    }

    // ---- collapsed pill: music or call ----

    private readonly System.Windows.Threading.DispatcherTimer _meetingTick = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private double _mine, _theirs;

    private void OnMeetingChanged(NotchViewModel vm)
    {
        var call = Meetings?.Current;
        vm.MeetingIcon = call?.Icon;
        TeamsMic?.Reset();
        if (MediaOnScreen != null)
        {
            MediaOnScreen.MeetingProcess = call?.ProcessName;
            MediaOnScreen.Refresh();
        }
        UpdateMiniMode(vm);
    }

    private void UpdateMiniMode(NotchViewModel vm)
    {
        vm.MiniMode = Notchwick.Core.Meetings.MiniMode.Resolve(
            Meetings?.Current != null, MediaOnScreen?.IsMeetingOnScreen == true,
            Media?.Current.IsPlaying == true, MediaOnScreen?.IsOnScreen == true);

        // Sound levels and the mute button are read only while the call is on view in the pill.
        if (vm.MiniMode == Notchwick.Core.Meetings.MiniContent.Meeting)
        {
            if (Meetings?.Current is { } call && Notchwick.Core.Meetings.MeetingApps.IsTeams(call.ProcessName))
                TeamsMic?.Start(call.ProcessName);
            if (_meetingTick.IsEnabled) return;
            _mine = _theirs = 0;
            _meetingTick.Tick -= OnMeetingTick;
            _meetingTick.Tick += OnMeetingTick;
            OnMeetingTick(null, EventArgs.Empty);
            _meetingTick.Start();
        }
        else
        {
            _meetingTick.Stop();
            TeamsMic?.Stop();
        }
    }

    private void OnMeetingTick(object? sender, EventArgs e)
    {
        if (Meetings?.Current is not { } call) { _meetingTick.Stop(); return; }
        var (mine, theirs) = Meetings.ReadLevels();
        if (TeamsMic?.IsMuted == true) mine = 0; // Teams still hears you, the others do not
        _mine = Notchwick.Core.Meetings.WaveLevel.Next(_mine, Notchwick.Core.Meetings.WaveLevel.FromPeak(mine));
        _theirs = Notchwick.Core.Meetings.WaveLevel.Next(_theirs, Notchwick.Core.Meetings.WaveLevel.FromPeak(theirs));
        Notch?.SetMeeting(Notchwick.Core.Media.MediaProgress.Format(DateTime.UtcNow - call.StartedUtc), _mine, _theirs);
    }

    /// <summary>Read-only probes of every service; see <see cref="Diagnostics"/>.</summary>
    private static void RunDiagnostics(string file)
    {
        using var audio = new AudioDeviceService();
        Diagnostics.Register("audio.outputs", () => string.Join(" | ", audio.Devices.Outputs.Select(d => (d.IsDefault ? "*" : "") + d.Name)));
        Diagnostics.Register("audio.inputs", () => string.Join(" | ", audio.Devices.Inputs.Select(d => (d.IsDefault ? "*" : "") + d.Name)));
        Diagnostics.Register("audio.output", () => $"vol={audio.OutputVolume:0.00} muted={audio.OutputMuted}");
        Diagnostics.Register("audio.input", () => $"vol={audio.InputVolume:0.00} muted={audio.MicMuted}");
        var appVolume = new AppVolumeService();
        foreach (var id in new[] { "Spotify.exe", "chrome", "MSEdge", "308046B0AF4A39CB" })
            Diagnostics.Register($"appvolume[{id}]", () => appVolume.Get(id)?.ToString("0.00") ?? "no session");
        // Read-only: GetAccessStatus never prompts (RequestAccessAsync would).
        Diagnostics.Register("notifications.access", () =>
            global::Windows.UI.Notifications.Management.UserNotificationListener.Current.GetAccessStatus().ToString());
        Diagnostics.Register("notifications.current", () =>
        {
            var list = Task.Run(async () => await global::Windows.UI.Notifications.Management.UserNotificationListener.Current
                .GetNotificationsAsync(global::Windows.UI.Notifications.NotificationKinds.Toast)).GetAwaiter().GetResult();
            // App names only — never the content.
            return $"{list.Count}: " + string.Join(", ", list.Select(n => n.AppInfo?.DisplayInfo?.DisplayName ?? "?").Distinct());
        });
        Diagnostics.Register("notifications.event", () =>
        {
            try
            {
                var l = global::Windows.UI.Notifications.Management.UserNotificationListener.Current;
                void H(object s, object e) { }
                l.NotificationChanged += H;
                l.NotificationChanged -= H;
                return "subscribable";
            }
            catch (Exception e) { return $"not available: 0x{e.HResult:X8} {e.Message.Trim()}"; }
        });
        Diagnostics.Register("stats", () =>
        {
            var s = new SystemStatsService().SampleNow();
            return $"cpu={s.Cpu:0} gpu={(s.Gpu is { } g ? g.ToString("0") : "n/a")} ram={s.RamPercent:0}% {s.RamUsedGb:0.0}/{s.RamTotalGb:0.0}GB";
        });
        var brightness = new BrightnessService();
        Diagnostics.Register("brightness", () => brightness.IsSupported ? $"supported level={brightness.Get()}" : "unsupported");
        Diagnostics.Register("power", () => new PowerModeService().Get().ToString());
        Diagnostics.Register("nightlight", () => new NightLightService().Get()?.ToString() ?? "unknown format");
        Diagnostics.Register("battery", () => BatteryService.Read().ToString());
        var radios = new RadioService();
        Diagnostics.Register("wifi", () => Task.Run(() => radios.GetAsync(RadioKind.WiFi)).GetAwaiter().GetResult()?.ToString() ?? "n/a");
        Diagnostics.Register("bluetooth", () => Task.Run(() => radios.GetAsync(RadioKind.Bluetooth)).GetAwaiter().GetResult()?.ToString() ?? "n/a");
        Diagnostics.Register("fullscreen", () => FullscreenService.Probe().Detail); // read-only
        Diagnostics.Register("banners", () => // read-only: what the "hide banners" switch would change
        {
            var apps = BannerService.ReadApps();
            var plan = Notchwick.Core.Notifications.BannerPlan.Hide(apps, new Dictionary<string, int?>());
            return $"apps={apps.Count} wouldHide={plan.ToHide.Count} alreadyOff={string.Join(",", apps.Where(a => a.ShowBanner == 0).Select(a => a.AppKey))} " +
                   $"notInCenter={string.Join(",", apps.Where(a => a.ShowInActionCenter == 0).Select(a => a.AppKey))} backup={File.Exists(Path.Combine(Log.Folder, "banner-backup.json"))}";
        });
        Diagnostics.Write(file);
    }

    private MediaViewModel? _mediaVm;
    private ClipboardViewModel? _clipboardVm;
    private NotificationsViewModel? _notificationsVm;
    private CalendarViewModel? _calendarVm;
    private TimeViewModel? _timeVm;
    private AudioViewModel? _audioVm;
    private SystemViewModel? _systemVm;
    private ControlsViewModel? _controlsVm;
    private SettingsViewModel? _settingsVm;
    public static SystemStatsService? Stats { get; private set; }
    public static MediaService? Media { get; private set; }
    public static MediaOnScreenService? MediaOnScreen { get; private set; }
    public static NotificationService? Notifications { get; private set; }
    public static ClipboardService? Clipboard { get; private set; }
    public static ClockService? Clocks { get; private set; }
    public static UpdateService? Updates { get; private set; }
    public static EventService? Events { get; private set; }
    public static DrawerViewModel? Drawer { get; private set; }
    public static AudioDeviceService? Audio { get; private set; }
    public static MeetingService? Meetings { get; private set; }
    public static TeamsMicService? TeamsMic { get; private set; }
    public static HotkeyService? Hotkeys { get; private set; }
    public static VolumeKeyHook? VolumeKeys { get; private set; }
    public static FullscreenService? Fullscreen { get; private set; }
    public static BannerService? Banners { get; private set; }
    public static TaskbarTintService? TaskbarTint { get; private set; }

    /// <summary>Starts/stops per-tab polling so nothing ticks while the notch is closed.</summary>
    private void OnExpandedChanged(bool expanded)
    {
        _mediaVm?.SetActive(expanded);
    }

    /// <summary>System stats only sample while the System tab is actually on screen.</summary>
    private void UpdateStatsActive(NotchViewModel vm)
    {
        if (vm.IsExpanded && vm.SelectedTab == NotchTab.System) Stats?.Start();
        else Stats?.Stop();

        // Controls re-read the machine state each time the tab comes into view.
        var controlsVisible = vm.IsExpanded && vm.SelectedTab == NotchTab.Controls;
        if (controlsVisible != _controlsVisible) { _controlsVisible = controlsVisible; _controlsVm?.SetActive(controlsVisible); }
    }

    private bool _controlsVisible;

    /// <summary>Builds the view for a notch tab; tabs not implemented yet return null (placeholder).</summary>
    private FrameworkElement? CreateTabOrNull(NotchTab tab) => tab switch
    {
        NotchTab.Media => new MediaTab(_mediaVm!),
        NotchTab.Notifications => new NotificationsTab(_notificationsVm!),
        NotchTab.Calendar => new CalendarTab(_calendarVm!),
        NotchTab.Time => new TimeTab(_timeVm!),
        NotchTab.Clipboard => new ClipboardTab(_clipboardVm!),
        NotchTab.Drawer => new DrawerTab(Drawer!),
        NotchTab.Audio when _audioVm != null => new AudioTab(_audioVm),
        NotchTab.System => new SystemTab(_systemVm!),
        NotchTab.Controls => new ControlsTab(_controlsVm!),
        NotchTab.Settings => new SettingsTab(_settingsVm!),
        _ => null,
    };

    private FrameworkElement CreateTab(NotchTab tab) =>
        CreateTabOrNull(tab) ?? new System.Windows.Controls.TextBlock
        {
            Text = tab.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

    private void CreateTray()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Ayarlar", null, (_, _) => Notch?.Open(NotchTab.Settings));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (_, _) => ExitApp());

        using var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))!.Stream;
        _tray = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(iconStream),
            Text = "Notchwick",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.MouseClick += (_, a) => { if (a.Button == Forms.MouseButtons.Left) Notch?.Toggle(); };
    }

    public void ExitApp()
    {
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // First what must not be missed: Windows' own banners and the clipboard history. One failing step must
        // not keep the others from running.
        IDisposable?[] parts = [Banners, Clipboard, Clocks, Events, Updates, TaskbarTint, _quit, Drawer, Audio, TeamsMic, Meetings, Hotkeys, VolumeKeys, Fullscreen,
            MediaOnScreen, _tray, _singleInstance, _legacyInstance];
        foreach (var part in parts)
        {
            try { part?.Dispose(); }
            catch (Exception ex) { Log.Error("exit", ex); }
        }
        base.OnExit(e);
    }
}
