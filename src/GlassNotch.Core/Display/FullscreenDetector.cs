using GlassNotch.Core.Geometry;

namespace GlassNotch.Core.Display;

public static class FullscreenDetector
{
    /// <summary>
    /// True when the window covers the whole monitor (it may overhang the edges). Shell windows such as the
    /// desktop and the taskbar also cover it but are never "full screen".
    /// </summary>
    public static bool IsFullscreen(Rect window, Rect monitor, bool isShellWindow)
        => !isShellWindow
           && window.X <= monitor.X && window.Y <= monitor.Y
           && window.X + window.Width >= monitor.X + monitor.Width
           && window.Y + window.Height >= monitor.Y + monitor.Height;
}
