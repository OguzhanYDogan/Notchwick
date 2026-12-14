using System.Runtime.InteropServices;
using System.Windows.Threading;
using GlassNotch.Core.Media;

namespace GlassNotch.Services;

/// <summary>
/// Takes the keyboard's volume keys from Windows (a low-level keyboard hook, a standard documented Windows
/// feature) so the notch can show the level instead of the Windows indicator. Only the three volume keys are
/// taken, and only while <c>shouldIntercept</c> says so; everything else passes through. When GlassNotch exits
/// or dies, Windows removes the hook and the keys go back to Windows.
/// </summary>
public sealed class VolumeKeyHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104;

    private readonly Func<bool> _shouldIntercept;
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly HookProc _proc; // kept in a field: the GC must not collect the delegate Windows calls
    private nint _hook;

    /// <summary>A volume key went down (repeats while held). Raised on the UI thread, after the hook returned.</summary>
    public event Action<VolumeKey>? Pressed;

    public VolumeKeyHook(Func<bool> shouldIntercept)
    {
        _shouldIntercept = shouldIntercept;
        _proc = OnKey;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == 0) Log.Error($"volumekeys.hook failed (error {Marshal.GetLastWin32Error()})", null);
    }

    private nint OnKey(int code, nint message, nint data)
    {
        // Windows drops a hook that answers slowly, so nothing slow happens here: the volume change is queued.
        if (code >= 0)
        {
            var key = VolumeKeys.From((uint)Marshal.ReadInt32(data)); // KBDLLHOOKSTRUCT.vkCode
            if (key != VolumeKey.None && _shouldIntercept())
            {
                if (message == WM_KEYDOWN || message == WM_SYSKEYDOWN)
                    _ui.BeginInvoke(() =>
                    {
                        try { Pressed?.Invoke(key); }
                        catch (Exception e) { Log.Error("volumekeys.pressed", e); }
                    });
                return 1; // swallowed, key up as well, so Windows never sees half a press
            }
        }
        return CallNextHookEx(_hook, code, message, data);
    }

    public void Dispose()
    {
        if (_hook == 0) return;
        UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    private delegate nint HookProc(int code, nint message, nint data);

    [DllImport("user32.dll", SetLastError = true)] private static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandle(string? name);
}
