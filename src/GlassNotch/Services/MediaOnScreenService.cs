using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using GlassNotch.Core.Media;

namespace GlassNotch.Services;

/// <summary>
/// Watches whether the app playing media is the window in front (see <see cref="MediaOnScreen"/>), so the
/// collapsed notch can drop its playing indicator while you are looking at the player itself. Checked on every
/// foreground change, and once a second while something plays, since switching browser tabs changes only the
/// window title. Nothing runs while nothing plays.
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
    public event Action<bool>? Changed;

    public MediaOnScreenService(MediaService media)
    {
        _media = media;
        _proc = (_, _, _, _, _, _, _) => Check();
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0, _proc, 0, 0, WINEVENT_OUTOFCONTEXT);
        _poll.Tick += (_, _) => Check();
    }

    /// <summary>Playback started, stopped or changed track: re-check now and poll only while playing.</summary>
    public void Refresh()
    {
        if (_media.Current.IsPlaying) _poll.Start();
        else _poll.Stop();
        Check();
    }

    private void Check()
    {
        bool now;
        try
        {
            var current = _media.Current;
            now = current.IsPlaying && IsForeground(current.Title);
        }
        catch (Exception ex) { Log.Error("mediaonscreen.check", ex); return; }
        if (now == IsOnScreen) return;
        IsOnScreen = now;
        Changed?.Invoke(now);
    }

    private bool IsForeground(string mediaTitle)
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == 0 || IsIconic(hwnd)) return false;
        GetWindowThreadProcessId(hwnd, out var pid);
        var title = new StringBuilder(512);
        GetWindowText(hwnd, title, title.Capacity);
        return MediaOnScreen.IsShowing(_media.SourceAppId, ProcessName(pid), title.ToString(), mediaTitle);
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
