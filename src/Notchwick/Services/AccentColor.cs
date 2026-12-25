using Windows.UI.ViewManagement;
using Color = System.Windows.Media.Color;

namespace Notchwick.Services;

/// <summary>The Windows accent colour, lighter on dark themes and darker on light ones, so it reads well.</summary>
public static class AccentColor
{
    // Kept: the change event stops when the object is collected.
    private static UISettings? _settings;

    /// <summary>Windows colours changed (also when only light or dark mode did). Not raised on the UI thread.</summary>
    public static event Action? Changed;

    public static Color Read(Color fallback, bool onLight)
    {
        try
        {
            if (_settings == null)
            {
                _settings = new UISettings();
                _settings.ColorValuesChanged += (_, _) => Changed?.Invoke();
            }
            var c = _settings.GetColorValue(onLight ? UIColorType.AccentDark1 : UIColorType.AccentLight1);
            return Color.FromArgb(c.A, c.R, c.G, c.B);
        }
        catch (Exception ex)
        {
            Log.Error("accent.read", ex);
            return fallback;
        }
    }
}
