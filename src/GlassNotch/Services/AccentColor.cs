using Windows.UI.ViewManagement;
using Color = System.Windows.Media.Color;

namespace GlassNotch.Services;

/// <summary>The Windows accent colour, in its lighter shade that reads well on the dark glass.</summary>
public static class AccentColor
{
    public static Color Read(Color fallback)
    {
        try
        {
            var c = new UISettings().GetColorValue(UIColorType.AccentLight1);
            return Color.FromArgb(c.A, c.R, c.G, c.B);
        }
        catch (Exception ex)
        {
            Log.Error("accent.read", ex);
            return fallback;
        }
    }
}
