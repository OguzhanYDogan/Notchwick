using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using GlassNotch.Core.Media;
using GlassNotch.Core.Meetings;

namespace GlassNotch.Services;

/// <summary>
/// Watches whether the app playing media is the window in front (see <see cref="MediaOnScreen"/>), so the
/// collapsed notch can drop its playing indicator while you are looking at the player itself. Checked on every
/// foreground change, and once a second while something plays, since switching browser tabs changes only the
/// window title. Nothing runs while nothing plays and no call is on.
/// </summary>
public sealed class MediaOnScreenService : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003, WINEVENT_OUTOFCONTEXT = 0x0000;

    private readonly MediaService _media;
    private readonly WinEventProc _proc; // kept alive: the hook holds a pointer to it
    private readonly nint _hook;
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(1) };
    private (uint Pid, string Name) _lastProcess;

    public bool IsOnScreen { get; private set; }
    /// <summary>The app in a call is the window in front (never true for a browser).</summary>
    public bool IsMeetingOnScreen { get; private set; }

    /// <summary>Process name of the app in a call, or null. Set it, then call <see cref="Refresh"/>.</summary>
    public string? MeetingProcess { get; set; }

    public event Action? Changed;

    public MediaOnScreenService(MediaService media)
    {
        _media = media;
        _proc = (_, _, _, _, _, _, _) => Check();
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, _proc, 0, 0, WINEVENT_OUTOFCONTEXT);
        _poll.Tick += (_, _) => Check();
    }

    /// <summary>
    /// Playback or a call started, stopped or changed: re-check now, and poll only while either is on. The poll
    /// also catches a window that Windows reports in front while it is still being restored from minimized.
    /// </summary>
    public void Refresh()
    {
        if (_media.Current.IsPlaying || MeetingProcess != null) _poll.Start();
        else _poll.Stop();
        Check();
    }

    private void Check()
    {
        bool media, meeting;
        try
        {
            var current = _media.Current;
            var (process, title) = Foreground();
            media = current.IsPlaying && MediaOnScreen.IsShowing(_media.SourceAppId, process, title, current.Title);
            // A browser call cannot be told apart from its other tabs: it never counts as on screen.
            meeting = MeetingProcess is { } app && !MeetingApps.IsBrowser(app)
                && string.Equals(process, app, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) { Log.Error("mediaonscreen.check", ex); return; }
        if (media == IsOnScreen && meeting == IsMeetingOnScreen) return;
        IsOnScreen = media;
        IsMeetingOnScreen = meeting;
        Changed?.Invoke();
    }

    private (string Process, string Title) Foreground()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == 0 || IsIconic(hwnd)) return ("", "");
        GetWindowThreadProcessId(hwnd, out var pid);
        var title = new StringBuilder(512);
        GetWindowText(hwnd, title, title.Capacity);
        return (ProcessName(pid), title.ToString());
    }

    /// <summary>The same window stays in front between polls: look its process up once.</summary>
    private string ProcessName(uint pid)
    {
        if (pid == 0) return "";
        if (_lastProcess.Pid == pid) return _lastProcess.Name;
        string name;
        try { using var p = Process.GetProcessById((int)pid); name = p.ProcessName; }
        catch { name = ""; }
        _lastProcess = (pid, name);
        return name;
    }

    public void Dispose()
    {
        _poll.Stop();
        if (_hook != 0) UnhookWinEvent(_hook);
    }

    private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint hwnd, StringBuilder text, int max);
}
