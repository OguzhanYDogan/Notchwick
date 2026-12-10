using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using GlassNotch.Core.Display;

namespace GlassNotch.Services;

/// <summary>
/// Watches whether the foreground window fills the primary screen (video, game, presentation).
/// Re-checked on every foreground change and once a second, since a window can go full screen without
/// changing focus (F11, a video's full-screen button).
/// </summary>
public sealed class FullscreenService : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003, WINEVENT_OUTOFCONTEXT = 0x0000;
    private static readonly HashSet<string> ShellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    private readonly WinEventProc _proc; // kept alive: the hook holds a pointer to it
    private readonly nint _hook;
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(1) };

    public bool IsFullscreen { get; private set; }
    public event Action<bool>? Changed;

    public FullscreenService()
    {
        _proc = (_, _, _, _, _, _, _) => Check();
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, _proc, 0, 0, WINEVENT_OUTOFCONTEXT);
        _poll.Tick += (_, _) => Check();
        _poll.Start();
        Check();
    }

    private void Check()
    {
        bool now;
        try { now = Probe().Fullscreen; }
        catch (Exception ex) { Log.Error("fullscreen.check", ex); return; }
        if (now == IsFullscreen) return;
        IsFullscreen = now;
        Changed?.Invoke(now);
    }

    /// <summary>Read-only look at the foreground window (also used by --diag).</summary>
    public static (bool Fullscreen, string Detail) Probe()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == 0 || !IsWindowVisible(hwnd) || IsIconic(hwnd)) return (false, "no foreground window");

        GetWindowThreadProcessId(hwnd, out var pid);
        var cls = new StringBuilder(256);
        GetClassName(hwnd, cls, cls.Capacity);
        // Our own windows (the notch, menus) and the shell never count.
        var shell = pid == (uint)Environment.ProcessId || ShellClasses.Contains(cls.ToString());
        // A maximized window with a title bar fills the screen only when the taskbar auto-hides; not full screen.
        var maximized = IsZoomed(hwnd) && (GetWindowLong(hwnd, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;

        GetWindowRect(hwnd, out var r);
        var window = new GRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        var monitor = new GRect(0, 0, GetSystemMetrics(0), GetSystemMetrics(1)); // primary screen, where the notch is
        var full = FullscreenDetector.IsFullscreen(window, monitor, shell || maximized);
        return (full, $"class={cls} pid={pid} rect={r.Left},{r.Top},{r.Right},{r.Bottom} screen={monitor.Width}x{monitor.Height} shell={shell} maximized={maximized} fullscreen={full}");
    }

    public void Dispose()
    {
        _poll.Stop();
        if (_hook != 0) UnhookWinEvent(_hook);
    }

    private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] private static extern int GetWindowLong(nint hwnd, int index);
    private const int GWL_STYLE = -16, WS_CAPTION = 0x00C00000;
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out RECT r);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
}
