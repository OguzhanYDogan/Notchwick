using Windows.UI.ViewManagement;
using Color = System.Windows.Media.Color;

namespace Notchwick.Services;

/// <summary>The Windows accent colour, lighter on dark themes and darker on light ones, so it reads well.</summary>
public static class AccentColor
{
    public static Color Read(Color fallback, bool onLight)
    {
        try
        {
            var c = new UISettings().GetColorValue(onLight ? UIColorType.AccentDark1 : UIColorType.AccentLight1);
            return Color.FromArgb(c.A, c.R, c.G, c.B);
        }
        catch (Exception ex)
        {
            Log.Error("accent.read", ex);
            return fallback;
        }
    }
}
