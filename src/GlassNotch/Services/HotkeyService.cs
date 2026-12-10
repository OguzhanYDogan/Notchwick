using System.Runtime.InteropServices;
using System.Windows.Interop;
using GlassNotch.Core.Settings;

namespace GlassNotch.Services;

/// <summary>
/// System-wide shortcuts via RegisterHotKey on a message-only window. A shortcut another app already owns
/// cannot be registered; it is reported as unavailable instead of failing.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly nint HWND_MESSAGE = -3;

    private readonly HwndSource _source;
    private readonly Dictionary<int, Hotkey> _registered = new();
    private readonly Dictionary<HotkeyAction, Action> _handlers = new();

    public HotkeyService(IReadOnlyList<Hotkey> hotkeys)
    {
        _source = new HwndSource(new HwndSourceParameters("GlassNotchHotkeys") { ParentWindow = HWND_MESSAGE, WindowStyle = 0 });
        _source.AddHook(Hook);
        for (var i = 0; i < hotkeys.Count; i++)
        {
            var h = hotkeys[i];
            if (RegisterHotKey(_source.Handle, i + 1, (uint)h.Modifiers | MOD_NOREPEAT, h.VirtualKey))
                _registered[i + 1] = h;
            else Log.Error($"hotkey {h.Display} unavailable (error {Marshal.GetLastWin32Error()})", null);
        }
    }

    public void On(HotkeyAction action, Action handler) => _handlers[action] = handler;

    /// <summary>False when another app owns the shortcut.</summary>
    public bool IsAvailable(Hotkey hotkey) => _registered.ContainsValue(hotkey);

    private nint Hook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _registered.TryGetValue((int)wParam, out var h) && _handlers.TryGetValue(h.Action, out var run))
        {
            handled = true;
            try { run(); }
            catch (Exception ex) { Log.Error("hotkey." + h.Action, ex); }
        }
        return 0;
    }

    public void Dispose()
    {
        foreach (var id in _registered.Keys) UnregisterHotKey(_source.Handle, id);
        _registered.Clear();
        _source.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
}
