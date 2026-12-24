using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using System.Windows.Threading;
using Notchwick.Core.Themes;

namespace Notchwick.Services;

/// <summary>
/// Lays the theme's colour under the Windows taskbar with SetWindowCompositionAttribute, and has Windows' light or
/// dark mode follow the theme (see <see cref="WindowsModeService"/>). The call is undocumented; if Windows drops it,
/// the taskbar just keeps its own look. The taskbar also takes that look back whenever it redraws its background, so
/// the colour is applied again on the messages that cause that, and when Start or another shell panel opens or
/// closes, for which there is no message.
/// </summary>
public sealed class TaskbarTintService : IDisposable
{
    private const int WM_SETTINGCHANGE = 0x001A, WM_DISPLAYCHANGE = 0x007E, WM_THEMECHANGED = 0x031A,
        WM_DWMCOMPOSITIONCHANGED = 0x031E, WM_DWMCOLORIZATIONCOLORCHANGED = 0x0320;
    private const int WCA_ACCENT_POLICY = 19, ACCENT_ENABLE_GRADIENT = 1;
    private const uint SMTO_ABORTIFHUNG = 2;

    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003, EVENT_OBJECT_CLOAKED = 0x8017, EVENT_OBJECT_UNCLOAKED = 0x8018;

    /// <summary>
    /// The taskbar resets its background some time after the event, not at once: repaint every frame for a moment
    /// so that no gap shows, then a few times more for a restarted Explorer.
    /// </summary>
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16), FramesFor = TimeSpan.FromMilliseconds(350),
        Pause = TimeSpan.FromMilliseconds(300), GiveUp = TimeSpan.FromSeconds(2.5);

    /// <summary>Start, search, notification centre and quick settings; task view.</summary>
    private static readonly HashSet<string> PanelClasses = ["Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow"];

    private static readonly int TaskbarCreated = (int)RegisterWindowMessage("TaskbarCreated");

    private readonly HwndSource _listener;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Send);
    private readonly Stopwatch _sinceReset = new();
    private readonly WinEventProc _onPanel; // kept alive: the hooks hold a pointer to it
    private nint[] _hooks = [];
    private uint _flip;
    private readonly WindowsModeService _mode;
    private bool _enabled;
    private bool _tinted;

    public TaskbarTintService(bool enabled, WindowsModeService mode)
    {
        _mode = mode;
        // A hidden top-level window: message-only windows do not get broadcasts.
        _listener = new HwndSource(new HwndSourceParameters("NotchwickTaskbar")
        {
            Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), // WS_POPUP, not visible
        });
        _listener.AddHook(WndProc);
        _timer.Tick += (_, _) =>
        {
            if (_sinceReset.Elapsed > GiveUp) _timer.Stop();
            else if (_sinceReset.Elapsed > FramesFor) _timer.Interval = Pause;
            ApplyColor();
        };
        _onPanel = (_, _, hwnd, obj, _, _, _) => { if (obj == 0 && PanelClasses.Contains(ClassOf(hwnd))) Repaint(); };
        ThemeService.Changed += Apply;
        _enabled = enabled;
        _tinted = enabled; // a crash may have left a colour behind
        UpdateHooks();
        Apply();
    }

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        UpdateHooks();
        Apply();
    }

    private void UpdateHooks()
    {
        if (_enabled == _hooks.Length > 0) return;
        if (_enabled)
            _hooks = [Hook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND), Hook(EVENT_OBJECT_CLOAKED, EVENT_OBJECT_UNCLOAKED)];
        else
        {
            foreach (var hook in _hooks) UnhookWinEvent(hook);
            _hooks = [];
        }

        nint Hook(uint min, uint max) => SetWinEventHook(min, max, 0, _onPanel, 0, 0, 0);
    }

    /// <summary>
    /// On a new theme or switch. Not on Windows' own messages: a mode the user picks in Windows meanwhile stays.
    /// </summary>
    private void Apply()
    {
        try
        {
            if (_enabled) _mode.Follow(ThemeService.Current.IsLight);
            else _mode.Restore();
        }
        catch (Exception ex) { Log.Error("taskbar.mode", ex); }
        ApplyColor();
    }

    private void ApplyColor()
    {
        try
        {
            if (_enabled && TaskbarTint.For(ThemeService.Current, WindowsModeService.IsLight) is { } color)
            {
                // Windows ignores the colour it was given last, even after a reset: one step of blue makes it another.
                var abgr = TaskbarTint.ToAbgr(color) ^ (_flip ^= 0x10000);
                foreach (var taskbar in Taskbars()) SetAccent(taskbar, abgr);
                _tinted = true;
            }
            else Restore();
        }
        catch (Exception ex) { Log.Error("taskbar.tint", ex); }
    }

    /// <summary>Has the taskbar draw its own background again.</summary>
    private void Restore()
    {
        if (!_tinted) return;
        _tinted = false;
        foreach (var taskbar in Taskbars())
            SendMessageTimeout(taskbar, WM_DWMCOMPOSITIONCHANGED, 1, 0, SMTO_ABORTIFHUNG, 500, out _);
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (_enabled && (msg == TaskbarCreated || msg is WM_SETTINGCHANGE or WM_DISPLAYCHANGE or WM_THEMECHANGED
            or WM_DWMCOMPOSITIONCHANGED or WM_DWMCOLORIZATIONCOLORCHANGED)) Repaint();
        return 0;
    }

    private void Repaint()
    {
        _sinceReset.Restart();
        _timer.Interval = Frame;
        _timer.Start();
    }

    private static string ClassOf(nint hwnd)
    {
        var name = new StringBuilder(64);
        GetClassName(hwnd, name, name.Capacity);
        return name.ToString();
    }

    /// <summary>The main taskbar and the ones on other monitors.</summary>
    private static IEnumerable<nint> Taskbars()
    {
        if (FindWindowEx(0, 0, "Shell_TrayWnd", null) is var main and not 0) yield return main;
        for (nint other = 0; (other = FindWindowEx(0, other, "Shell_SecondaryTrayWnd", null)) != 0;) yield return other;
    }

    private static unsafe void SetAccent(nint hwnd, uint abgr)
    {
        var policy = new AccentPolicy { State = ACCENT_ENABLE_GRADIENT, Flags = 2, Color = abgr };
        var data = new CompositionData { Attribute = WCA_ACCENT_POLICY, Data = &policy, Size = sizeof(AccentPolicy) };
        SetWindowCompositionAttribute(hwnd, ref data);
    }

    public void Dispose()
    {
        ThemeService.Changed -= Apply;
        _enabled = false;
        UpdateHooks();
        _timer.Stop();
        try { _mode.Restore(); _mode.Flush(); }
        catch (Exception ex) { Log.Error("taskbar.mode", ex); }
        Restore();
        _listener.Dispose();
    }

    private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)] private struct AccentPolicy { public int State, Flags; public uint Color; public int Animation; }
    [StructLayout(LayoutKind.Sequential)] private unsafe struct CompositionData { public int Attribute; public void* Data; public int Size; }

    [DllImport("user32.dll")] private static extern int SetWindowCompositionAttribute(nint hwnd, ref CompositionData data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern nint FindWindowEx(nint parent, nint after, string cls, string? title);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, StringBuilder name, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] private static extern nint SendMessageTimeout(nint hwnd, uint msg, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
}
