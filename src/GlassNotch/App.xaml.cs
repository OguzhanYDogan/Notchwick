using System.IO;
using System.Windows;
using GlassNotch.Core.Clipboard;
using GlassNotch.Core.Settings;
using GlassNotch.Notch;
using GlassNotch.Notch.Tabs;
using GlassNotch.Services;
using Forms = System.Windows.Forms;

namespace GlassNotch;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private Forms.NotifyIcon? _tray;

    public static SettingsStore SettingsStore { get; } = new(Path.Combine(Log.Folder, "settings.json"));
    public static AppSettings Settings { get; private set; } = new();
    public static NotchWindow? Notch { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) => { Log.Error("dispatcher", args.Exception); args.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Error("domain", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => { Log.Error("task", args.Exception); args.SetObserved(); };

        _singleInstance = new Mutex(true, "GlassNotch.SingleInstance", out var isNew);
        if (!isNew) { Shutdown(); return; }

        Settings = SettingsStore.Load();
        var vm = new NotchViewModel();

        Media = new MediaService();
        _mediaVm = new MediaViewModel(Media);
        Media.Changed += (state, cover) => { vm.IsPlaying = state.IsPlaying; vm.MiniCover = cover; };
        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(NotchViewModel.IsExpanded)) OnExpandedChanged(vm.IsExpanded);
        };
        _ = Media.StartAsync();

        Clipboard = new ClipboardService(new ClipboardStore(Log.Folder), Settings.ClipboardLimit);
        _clipboardVm = new ClipboardViewModel(Clipboard);

        Notch = new NotchWindow(vm, CreateTab);
        Notch.Show();
        CreateTray();
    }

    private MediaViewModel? _mediaVm;
    private ClipboardViewModel? _clipboardVm;
    public static MediaService? Media { get; private set; }
    public static ClipboardService? Clipboard { get; private set; }

    /// <summary>Starts/stops per-tab polling so nothing ticks while the notch is closed.</summary>
    private void OnExpandedChanged(bool expanded)
    {
        _mediaVm?.SetActive(expanded);
    }

    /// <summary>Builds the view for a notch tab; tabs not implemented yet return null (placeholder).</summary>
    private FrameworkElement? CreateTabOrNull(NotchTab tab) => tab switch
    {
        NotchTab.Media => new MediaTab(_mediaVm!),
        NotchTab.Clipboard => new ClipboardTab(_clipboardVm!),
        _ => null,
    };

    private FrameworkElement CreateTab(NotchTab tab) =>
        CreateTabOrNull(tab) ?? new System.Windows.Controls.TextBlock
        {
            Text = tab.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (System.Windows.Media.Brush)FindResource("SubTextBrush"),
        };

    private void CreateTray()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Ayarlar", null, (_, _) => Notch?.Open(NotchTab.Settings));
        var restore = new Forms.ToolStripMenuItem("Windows görev çubuğunu geri getir") { Enabled = false, Name = "restoreTaskbar" };
        menu.Items.Add(restore);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (_, _) => ExitApp());

        using var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))!.Stream;
        _tray = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(iconStream),
            Text = "GlassNotch",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.MouseClick += (_, a) => { if (a.Button == Forms.MouseButtons.Left) Notch?.Toggle(); };
    }

    public static Forms.ContextMenuStrip? TrayMenu => (Current as App)?._tray?.ContextMenuStrip;

    public void ExitApp()
    {
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Clipboard?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
