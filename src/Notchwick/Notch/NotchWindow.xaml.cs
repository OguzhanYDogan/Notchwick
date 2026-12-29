using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Notchwick.Core.Geometry;
using Notchwick.Interop;

namespace Notchwick.Notch;

public partial class NotchWindow : Window
{
    public const double CollapsedWidth = 200, IdleHeight = 13, PlayingHeight = 26;

    /// <summary>Collapsed height: a thin strip when idle, taller with music or a call (room for icon + wave).</summary>
    private double CollapsedHeight => _clock is { } clock ? clock.IsLast ? LastHeight : ClockHeight : ViewModel.MiniMode != Notchwick.Core.Meetings.MiniContent.None ? PlayingHeight : IdleHeight;
    public const double ExpandedWidth = 560, ExpandedHeight = 264;
    private static readonly TimeSpan OpenDelay = TimeSpan.FromMilliseconds(150);
    private static readonly Duration AnimDuration = new(TimeSpan.FromMilliseconds(250));

    private static readonly (NotchTab Tab, string Glyph, string Tip)[] Tabs =
    [
        (NotchTab.Media, "", "Medya"),
        (NotchTab.Notifications, "\uEA8F", "Bildirimler"),
        (NotchTab.Calendar, "\uE787", "Takvim"),
        (NotchTab.Time, "", "Zaman"),
        (NotchTab.Clipboard, "", "Pano"),
        (NotchTab.Drawer, "", "Dosya çekmecesi"),
        (NotchTab.Audio, "", "Ses cihazları"),
        (NotchTab.System, "", "Sistem"),
        (NotchTab.Controls, "", "Kontrol paneli"),
        (NotchTab.Settings, "", "Ayarlar"),
    ];

    private readonly DispatcherTimer _hoverTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly Dictionary<NotchTab, FrameworkElement> _tabViews = new();
    private readonly Func<NotchTab, FrameworkElement>? _tabFactory;
    private DateTime? _insideSince, _outsideSince;

    // Notification banner
    public const double NotifyWidth = 400, NotifyHeight = 86;
    private static readonly TimeSpan NotifyDuration = TimeSpan.FromSeconds(5);
    private const int MaxQueuedNotifications = 10;
    private readonly Notchwick.Core.Notifications.BoundedQueue<Notchwick.Services.NotificationInfo> _notifyQueue = new(MaxQueuedNotifications);
    private readonly DispatcherTimer _notifyTimer = new() { Interval = NotifyDuration };
    private bool _notifying;

    // Volume strip (volume keys)
    public const double OsdWidth = 380, OsdHeight = 40;
    private const double OsdBarWidth = 110;
    private readonly DispatcherTimer _osdTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _osdShowing, _notifyPaused;
    private nint _hwnd;

    public NotchViewModel ViewModel { get; }

    /// <summary>When true the notch stays open regardless of the cursor (e.g. while a text box has focus).</summary>
    public bool Pinned { get; set; }

    /// <summary>Opened by hotkey or tray menu: kept open until the cursor has been over it once.</summary>
    private bool _awaitingVisit;

    private DateTime _holdUntil;

    /// <summary>
    /// Keeps the open notch open without the cursor: for a time, or (for something to be watched) until the cursor has
    /// been over it once. Ends when the notch closes or another tab is chosen.
    /// </summary>
    public void HoldOpen(TimeSpan time, bool untilVisited = false)
    {
        if (!ViewModel.IsExpanded) return;
        _holdUntil = DateTime.UtcNow + time;
        _awaitingVisit = untilVisited && !CursorInsidePill();
    }

    public NotchWindow(NotchViewModel vm, Func<NotchTab, FrameworkElement>? tabFactory = null)
    {
        InitializeComponent();
        ViewModel = vm;
        _tabFactory = tabFactory;
        DataContext = vm;
        BuildTabBar();
        TabLens.Place = PlaceTabLens;
        InitGlass();
        InitDrop();
        Reposition();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotchViewModel.SelectedTab)) ShowTab(vm.SelectedTab);
            if (e.PropertyName is nameof(NotchViewModel.MiniMode) or nameof(NotchViewModel.IsMicMuted) or nameof(NotchViewModel.MeetingIcon) or nameof(NotchViewModel.IsMeetingMuted)
                or nameof(NotchViewModel.MiniCover)) UpdateMini();
        };
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.AddExStyle(_hwnd, NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(Reposition);
        _hoverTimer.Tick += (_, _) => OnHoverTick();
        _hoverTimer.Start();
        _notifyTimer.Tick += (_, _) => NextNotification();
        _osdTimer.Tick += (_, _) => EndVolume(animateBack: true);
        ShowTab(vm.SelectedTab);
        UpdateMini(); // a call or music may already be going on at start-up
        // The content keeps its open size and stays centred under the growing pill: only its position changes per frame.
        Expanded.Width = ExpandedWidth - Expanded.Margin.Left - Expanded.Margin.Right;
        Expanded.Height = ExpandedHeight - Expanded.Margin.Top - Expanded.Margin.Bottom;
        Pill.SizeChanged += (_, _) => Canvas.SetLeft(Expanded, Math.Round((Pill.ActualWidth - ExpandedWidth) / 2));
    }

    public void Reposition()
    {
        var r = NotchGeometry.TopCenter(
            new GRect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight),
            ExpandedWidth, ExpandedHeight);
        Left = r.X;
        Top = r.Y;
    }

    /// <summary>Opens the notch on a given tab (tray menu, hotkey).</summary>
    public void Open(NotchTab tab)
    {
        if (_alarming) return; // answer that first
        SetSuppressed(false); // asked for explicitly: show it even over a full-screen app
        ViewModel.SelectedTab = tab;
        if (!ViewModel.IsExpanded) _awaitingVisit = true;
        SetExpanded(true);
    }

    public void Toggle()
    {
        if (_alarming) return;
        SetSuppressed(false);
        if (ViewModel.IsExpanded) { Pinned = false; SetExpanded(false); }
        else { _awaitingVisit = true; SetExpanded(true); }
    }

    /// <summary>Lets the window take keyboard focus (for text input); undone on collapse.</summary>
    public void AllowActivation()
    {
        if (_hwnd == 0) return;
        NativeMethods.RemoveExStyle(_hwnd, NativeMethods.WS_EX_NOACTIVATE);
        Pinned = true;
        Activate();
    }

    /// <summary>Text input is done (e.g. an editor closed): the notch closes by hover again and stops taking focus.</summary>
    public void EndActivation()
    {
        Pinned = false;
        if (_hwnd != 0) NativeMethods.AddExStyle(_hwnd, NativeMethods.WS_EX_NOACTIVATE);
    }

    private const double TabWidth = 34;
    private readonly List<Button> _tabButtons = []; // in the order of Tabs

    private void BuildTabBar()
    {
        foreach (var (tab, glyph, tip) in Tabs)
        {
            var b = new Button { Content = glyph, ToolTip = tip, Style = (Style)FindResource("TabButton"), Tag = false };
            if (tab is NotchTab.Drawer or NotchTab.Time) // drawn: the icon font has no drawer, and no stopwatch as light as the rest
            {
                var icon = new System.Windows.Shapes.Path { Style = (Style)FindResource(tab == NotchTab.Drawer ? "DrawerIcon" : "ClockIcon") };
                icon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = b });
                b.Content = icon;
            }
            b.Click += (_, _) => ViewModel.SelectedTab = tab;
            _tabButtons.Add(b);
            if (tab != NotchTab.Settings) { TabBar.Children.Add(b); continue; }
            b.Width = double.NaN;
            SettingsCorner.Children.Add(b);
        }
    }

    /// <summary>A dot on the settings button: there is something new to see there.</summary>
    public void MarkSettings(bool on)
    {
        SettingsMark.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        _tabButtons[^1].ToolTip = on ? "Ayarlar, yeni sürüm var" : "Ayarlar";
    }

    private void PlaceTabLens()
    {
        var index = Array.FindIndex(Tabs, t => t.Tab == ViewModel.SelectedTab);
        double width = TabLens.ActualWidth, height = TabLens.ActualHeight;
        var corner = ViewModel.SelectedTab == NotchTab.Settings;
        var pill = TabLens.Pill;
        (pill.HalfWidth, pill.HalfHeight, pill.Visible) = (corner ? height / 2 : TabWidth / 2 - 1, corner ? height / 2 : height / 2 - 1, index >= 0);
        pill.MoveTo(corner ? width - height / 2 : (width - TabWidth * TabBar.Children.Count) / 2 + (index + 0.5) * TabWidth, height / 2);
    }

    private void ShowTab(NotchTab tab)
    {
        for (var i = 0; i < Tabs.Length; i++)
            _tabButtons[i].Tag = Tabs[i].Tab == tab;
        if (!_tabViews.TryGetValue(tab, out var view))
        {
            view = _tabFactory?.Invoke(tab) ?? new TextBlock
            {
                Text = Tabs.First(t => t.Tab == tab).Tip,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            _tabViews[tab] = view;
        }
        _holdUntil = default;
        TabHost.Content = view;
        TabLens.Move();
    }

    private void UpdateMini()
    {
        var playing = ViewModel.MiniMode == Notchwick.Core.Meetings.MiniContent.Media;
        var meeting = ViewModel.MiniMode == Notchwick.Core.Meetings.MiniContent.Meeting;
        MeetingInfo.Visibility = MeetingWave.Visibility = meeting ? Visibility.Visible : Visibility.Collapsed;
        MeetingIconBrush.ImageSource = ViewModel.MeetingIcon;
        MeetingFallback.Visibility = ViewModel.MeetingIcon == null ? Visibility.Visible : Visibility.Collapsed;
        MiniCoverBrush.ImageSource = ViewModel.MiniCover;
        MiniCover.Visibility = playing ? Visibility.Visible : Visibility.Collapsed;
        MiniWave.Visibility = playing ? Visibility.Visible : Visibility.Collapsed;
        MiniMic.Visibility = ViewModel.IsMicMuted ? Visibility.Visible : Visibility.Collapsed;

        var muted = ViewModel.IsMeetingMuted;
        MeetingMic.Visibility = meeting && muted != null ? Visibility.Visible : Visibility.Collapsed;
        MeetingMic.Text = muted == true ? "\uF781" : "\uE720";
        MeetingMic.SetResourceReference(TextBlock.ForegroundProperty, muted == true ? "DangerBrush" : "SubTextBrush");

        var i = 0;
        foreach (System.Windows.Shapes.Rectangle bar in MiniWave.Children)
        {
            var scale = (System.Windows.Media.ScaleTransform)bar.RenderTransform;
            if (playing)
            {
                var anim = new DoubleAnimation(0.3, 1.0, new Duration(TimeSpan.FromMilliseconds(380 + 110 * i)))
                { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, anim);
            }
            else scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, null);
            i++;
        }

        PlaceClock(alone: !playing && !meeting);

        if (!ViewModel.IsExpanded && !_notifying && !_osdShowing && !_alarming && !_suppressed)
            AnimatePill(ClosedWidth, CollapsedHeight, Math.Ceiling(CollapsedHeight / 2));
    }


    // Call wave: each bar a share of the level, so it reads as a wave rather than one block.
    private static readonly double[] MeetingBarShape = [0.6, 1, 0.8, 0.5];
    private bool _mineSpeaking;

    /// <summary>
    /// One step of the call view (about ten a second): the elapsed time and the two smoothed levels (0–1). The
    /// louder side colours the wave; in silence it keeps the last colour so it does not flicker.
    /// </summary>
    public void SetMeeting(string elapsed, double mine, double theirs)
    {
        MeetingTime.Text = elapsed;
        if (mine > 0 || theirs > 0) _mineSpeaking = mine > theirs;
        var level = Math.Max(mine, theirs);
        var brush = (System.Windows.Media.Brush)FindResource(_mineSpeaking ? "MineBrush" : "TheirsBrush");
        var step = TimeSpan.FromMilliseconds(110);
        var i = 0;
        foreach (System.Windows.Shapes.Rectangle bar in MeetingWave.Children)
        {
            bar.Fill = brush;
            var target = 0.2 + 0.8 * level * MeetingBarShape[i++];
            ((System.Windows.Media.ScaleTransform)bar.RenderTransform)
                .BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(target, step));
        }
    }
    private void SetCornerRadius(double r) => Pill.CornerRadius = new CornerRadius(0, 0, r, r);

    /// <summary>Widens the collapsed pill to show a toast for a few seconds; queued if one is showing.</summary>
    public void ShowNotification(Notchwick.Services.NotificationInfo info)
    {
        if (_suppressed) return; // a full-screen app is in front: no banner over it
        _notifyQueue.Enqueue(info);
        // While the notch is open it waits in the queue and is shown once the notch closes.
        if (!_notifying && !_osdShowing && !_alarming && !ViewModel.IsExpanded) NextNotification();
    }

    private void NextNotification()
    {
        if (ViewModel.IsExpanded) { StopNotifications(animateBack: false, clearQueue: false); return; }
        if (!_notifyQueue.TryDequeue(out var n)) { StopNotifications(animateBack: true); return; }
        NotifyIcon.ImageSource = n.Icon;
        NotifyApp.Text = n.App;
        NotifyTitle.Text = n.Title;
        NotifyBody.Text = n.Body;
        NotifyBody.Visibility = n.Body.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        if (!_notifying)
        {
            _notifying = true;
            Topmost = false; Topmost = true;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            Pill.BeginAnimation(WidthProperty, new DoubleAnimation(NotifyWidth, AnimDuration) { EasingFunction = ease });
            Pill.BeginAnimation(HeightProperty, new DoubleAnimation(NotifyHeight, AnimDuration) { EasingFunction = ease });
            SetCornerRadius(22);
            Mini.Visibility = Visibility.Collapsed;
            Notify.Visibility = Visibility.Visible;
        }
        Notify.Opacity = 0;
        Notify.BeginAnimation(OpacityProperty, new DoubleAnimation(1, AnimDuration) { BeginTime = TimeSpan.FromMilliseconds(80) });
        _notifyTimer.Stop();
        _notifyTimer.Start();
    }

    /// <summary>
    /// Volume keys: the collapsed pill widens into a strip with the level for 1.5 s after the last press. Not
    /// while the notch is open (the strip would sit on top of it) or hidden over a full-screen app. A banner
    /// that is showing steps aside and continues when the strip closes.
    /// </summary>
    public void ShowVolume(int level, bool muted)
    {
        if (ViewModel.IsExpanded || _suppressed || _alarming) return;
        OsdIcon.Text = Notchwick.Core.Media.VolumeGlyph.For(level, muted);
        OsdIcon.SetResourceReference(TextBlock.ForegroundProperty, muted ? "DangerBrush" : "TextBrush");
        OsdBar.Opacity = OsdValue.Opacity = muted ? 0.4 : 1;
        OsdValue.Text = Math.Clamp(level, 0, 100).ToString();
        OsdFill.BeginAnimation(WidthProperty, new DoubleAnimation(OsdBarWidth * Math.Clamp(level, 0, 100) / 100, TimeSpan.FromMilliseconds(120))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });

        if (!_osdShowing)
        {
            _osdShowing = true;
            if (_notifying)
            {
                _notifyPaused = true;
                _notifyTimer.Stop();
                Notify.BeginAnimation(OpacityProperty, null);
                Notify.Opacity = 0;
                Notify.Visibility = Visibility.Collapsed;
            }
            Topmost = false; Topmost = true;
            AnimatePill(OsdWidth, OsdHeight, 16);
            Mini.Visibility = Visibility.Collapsed;
            Osd.Visibility = Visibility.Visible;
            Osd.Opacity = 0;
            Osd.BeginAnimation(OpacityProperty, new DoubleAnimation(1, AnimDuration) { BeginTime = TimeSpan.FromMilliseconds(60) });
        }
        _osdTimer.Stop();
        _osdTimer.Start();
    }

    private void EndVolume(bool animateBack)
    {
        _osdTimer.Stop();
        if (!_osdShowing) return;
        _osdShowing = false;
        Osd.BeginAnimation(OpacityProperty, null);
        Osd.Opacity = 0;
        Osd.Visibility = Visibility.Collapsed;
        var paused = _notifyPaused;
        _notifyPaused = false;
        if (!animateBack) return;

        if (paused && _notifying)
        {
            // The banner that stepped aside comes back and gets its full time again.
            AnimatePill(NotifyWidth, NotifyHeight, 22);
            Notify.Visibility = Visibility.Visible;
            Notify.BeginAnimation(OpacityProperty, new DoubleAnimation(1, AnimDuration) { BeginTime = TimeSpan.FromMilliseconds(80) });
            _notifyTimer.Start();
        }
        else if (_notifyQueue.Count > 0) NextNotification(); // arrived while the strip was showing
        else
        {
            AnimatePill(ClosedWidth, CollapsedHeight, Math.Ceiling(CollapsedHeight / 2));
            Mini.Visibility = Visibility.Visible;
        }
    }

    private void AnimatePill(double width, double height, double cornerRadius)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Pill.BeginAnimation(WidthProperty, new DoubleAnimation(width, AnimDuration) { EasingFunction = ease });
        Pill.BeginAnimation(HeightProperty, new DoubleAnimation(height, AnimDuration) { EasingFunction = ease });
        SetCornerRadius(cornerRadius);
    }

    private void StopNotifications(bool animateBack, bool clearQueue = true)
    {
        _notifyTimer.Stop();
        if (clearQueue) _notifyQueue.Clear();
        if (!_notifying) return;
        _notifying = false;
        Notify.BeginAnimation(OpacityProperty, null);
        Notify.Opacity = 0;
        Notify.Visibility = Visibility.Collapsed;
        if (!animateBack) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Pill.BeginAnimation(WidthProperty, new DoubleAnimation(ClosedWidth, AnimDuration) { EasingFunction = ease });
        Pill.BeginAnimation(HeightProperty, new DoubleAnimation(CollapsedHeight, AnimDuration) { EasingFunction = ease });
        SetCornerRadius(Math.Ceiling(CollapsedHeight / 2));
        Mini.Visibility = Visibility.Visible;
    }

    private bool CursorInsidePill()
    {
        if (!IsLoaded || !NativeMethods.GetCursorPos(out var p)) return false;
        var topLeft = Pill.PointToScreen(new Point(0, 0));
        var bottomRight = Pill.PointToScreen(new Point(Pill.ActualWidth, Pill.ActualHeight));
        // A thin strip above y=0 is never reachable, so the very top pixel row counts as inside.
        return p.X >= topLeft.X && p.X <= bottomRight.X && p.Y >= topLeft.Y - 1 && p.Y <= bottomRight.Y;
    }

    private bool _suppressed;

    private int _dropGeneration; // a newer hide/show cancels the steps of an older one still running
    private const double DropSize = 22;

    /// <summary>
    /// Hides the notch while another app is full screen, like a water drop: the pill draws in to a drop,
    /// then the drop is pulled up into the top edge. Showing plays it in reverse: the drop falls and spreads.
    /// </summary>
    public void SetSuppressed(bool suppressed)
    {
        if (_suppressed == suppressed) return;
        _suppressed = suppressed;
        if (suppressed) _notifyQueue.Clear(); // full screen: Windows keeps them in the Action Center silently, so do we
        if (_alarming) return; // it stays; what follows it is as the app in front then asks for

        if (suppressed)
        {
            SetExpanded(false);
            if (_osdShowing) EndVolume(animateBack: false);
            if (_notifying) StopNotifications(animateBack: false);
            DropAway();
        }
        else FallOut();
    }

    private void DropAway()
    {
        var gen = ++_dropGeneration;
        Mini.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(120)));
        Pill.CornerRadius = new CornerRadius(0, 0, DropSize / 2, DropSize / 2);

        // 1) draw in: narrow to a round drop, slightly deeper than the pill
        var inEase = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var narrow = new DoubleAnimation(DropSize, TimeSpan.FromMilliseconds(280)) { EasingFunction = inEase };
        narrow.Completed += (_, _) =>
        {
            if (gen != _dropGeneration) return;
            // 2) pulled up into the edge, speeding up like surface tension snapping it back
            var up = new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseIn, Amplitude = 0.35 } };
            up.Completed += (_, _) => { if (gen == _dropGeneration) Hide(); };
            Pill.BeginAnimation(HeightProperty, up);
        };
        Pill.BeginAnimation(WidthProperty, narrow);
        Pill.BeginAnimation(HeightProperty, new DoubleAnimation(DropSize, TimeSpan.FromMilliseconds(280)) { EasingFunction = inEase });
    }

    private void FallOut()
    {
        var gen = ++_dropGeneration;
        // Start as a hidden drop at the edge (also covers a hide that was cut short).
        Pill.BeginAnimation(WidthProperty, null);
        Pill.BeginAnimation(HeightProperty, null);
        Pill.Width = DropSize;
        Pill.Height = 0;
        Pill.CornerRadius = new CornerRadius(0, 0, DropSize / 2, DropSize / 2);
        Mini.BeginAnimation(OpacityProperty, null);
        Mini.Opacity = 0;
        Show(); // ShowActivated is false: never takes focus from the app
        Topmost = false; Topmost = true;

        // 1) the drop falls out of the edge with a small bounce
        var fall = new DoubleAnimation(DropSize, TimeSpan.FromMilliseconds(220)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 } };
        fall.Completed += (_, _) =>
        {
            if (gen != _dropGeneration) return;
            if (ViewModel.IsExpanded) { Mini.BeginAnimation(OpacityProperty, null); Mini.Opacity = 1; return; } // opened by hotkey meanwhile
            // 2) and spreads back into the pill
            var spread = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };
            var d = TimeSpan.FromMilliseconds(320);
            Pill.BeginAnimation(WidthProperty, new DoubleAnimation(ClosedWidth, d) { EasingFunction = spread });
            Pill.BeginAnimation(HeightProperty, new DoubleAnimation(CollapsedHeight, d) { EasingFunction = spread });
            SetCornerRadius(Math.Ceiling(CollapsedHeight / 2));
            Mini.BeginAnimation(OpacityProperty, new DoubleAnimation(1, d) { BeginTime = TimeSpan.FromMilliseconds(160) });
        };
        Pill.BeginAnimation(HeightProperty, fall);
    }

    private void OnHoverTick()
    {
        if (_suppressed || _alarming) return;
        var inside = CursorInsidePill();
        if (!inside) _waitsForLeaving = false;
        else if (_waitsForLeaving && !ViewModel.IsExpanded) return;
        var now = DateTime.UtcNow;
        if (inside) { _outsideSince = null; _insideSince ??= now; _awaitingVisit = false; }
        else { _insideSince = null; _outsideSince ??= now; }

        if (!ViewModel.IsExpanded && inside && now - _insideSince >= OpenDelay) SetExpanded(true);
        else if (ViewModel.IsExpanded && NotchHover.ShouldClose(inside, Pinned || now < _holdUntil, _awaitingVisit, now - (_outsideSince ?? now)))
            SetExpanded(false);
    }

    private void SetExpanded(bool expanded)
    {
        if (ViewModel.IsExpanded == expanded) return;
        ViewModel.IsExpanded = expanded;
        if (expanded) ShowGlass(); // before the notch grows into the picture
        else HideGlass();
        Topmost = false; Topmost = true; // re-assert z-order above other topmost windows
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Pill.BeginAnimation(WidthProperty, new DoubleAnimation(expanded ? ExpandedWidth : ClosedWidth, AnimDuration) { EasingFunction = ease });
        Pill.BeginAnimation(HeightProperty, new DoubleAnimation(expanded ? ExpandedHeight : CollapsedHeight, AnimDuration) { EasingFunction = ease });
        SetCornerRadius(expanded ? 26 : Math.Ceiling(CollapsedHeight / 2));

        if (_osdShowing) EndVolume(animateBack: false);
        if (_notifying) StopNotifications(animateBack: false, clearQueue: false); // the rest is shown after the notch closes

        if (expanded)
        {
            Expanded.Visibility = Visibility.Visible;
            Mini.Visibility = Visibility.Collapsed;
            Expanded.BeginAnimation(OpacityProperty, new DoubleAnimation(1, AnimDuration));
        }
        else
        {
            Pinned = false;
            _awaitingVisit = false;
            _holdUntil = default;
            if (_hwnd != 0) NativeMethods.AddExStyle(_hwnd, NativeMethods.WS_EX_NOACTIVATE);
            var fade = new DoubleAnimation(0, new Duration(TimeSpan.FromMilliseconds(120)));
            fade.Completed += (_, _) =>
            {
                if (ViewModel.IsExpanded) return;
                Expanded.Visibility = Visibility.Collapsed;
                if (_alarming) return;
                Mini.Visibility = Visibility.Visible;
                if (_notifyQueue.Count > 0 && !_suppressed) NextNotification(); // what arrived while it was open
            };
            Expanded.BeginAnimation(OpacityProperty, fade);
        }
    }
}
