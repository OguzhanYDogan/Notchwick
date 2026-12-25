using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Notchwick.Core.Glass;
using Notchwick.Effects;
using Notchwick.Interop;
using Notchwick.Services;

namespace Notchwick.Notch;

/// <summary>
/// The glass of the open notch. A window cannot bend what lies behind it, so one picture of that part of the screen
/// is taken just before the notch opens, softened and drawn bent. It does not follow later changes on the desktop.
/// </summary>
public partial class NotchWindow
{
    private GlassEffect? _glass;
    private byte[]? _softened;
    private bool _refractsDesktop;

    /// <summary>Off: the notch keeps its plain, nearly opaque background and no picture is taken.</summary>
    public bool RefractsDesktop
    {
        get => _refractsDesktop;
        set
        {
            _refractsDesktop = value;
            if (!value) DropGlass();
            else if (ViewModel.IsExpanded) ShowGlass(); // switched on in the settings: at once
        }
    }

    private void InitGlass()
    {
        Pill.SizeChanged += (_, _) => UpdateGlass();
        Pill.MouseMove += (_, e) => PointGlass(e.GetPosition(Backdrop), true);
        Pill.MouseLeave += (_, e) => PointGlass(e.GetPosition(Backdrop), false);
        ThemeService.Changed += TintGlass;
    }

    /// <summary>Takes the picture if there is none; call before the notch starts to grow, or while it is open.</summary>
    private void ShowGlass()
    {
        if (!_refractsDesktop || !ShaderSupport.IsAvailable || _hwnd == 0) return;
        try
        {
            // Reopened while still closing: the notch covers most of the picture, so the last one stays.
            if (_softened == null || Pill.ActualHeight < ExpandedHeight / 2)
            {
                var toPixels = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
                var origin = PointToScreen(new Point());
                int width = (int)Math.Round(ExpandedWidth * toPixels.M11), height = (int)Math.Round(ExpandedHeight * toPixels.M22);
                var open = Pill.ActualHeight >= ExpandedHeight / 2;
                var pixels = open
                    ? TakeBehind((int)origin.X, (int)origin.Y, width, height)
                    : ScreenPicture.Take((int)origin.X, (int)origin.Y, width, height);
                if (pixels == null) { DropGlass(); return; }

                if (!open)
                {
                    // One pixel more on each side: the edge of the closed notch is soft.
                    var half = Pill.ActualWidth * toPixels.M11 / 2;
                    Core.Glass.Backdrop.HideNotch(pixels, width, height, (int)(width / 2.0 - half) - 1, (int)(width / 2.0 + half) + 2,
                        (int)Math.Ceiling(Pill.ActualHeight * toPixels.M22) + 1);
                }
                (_softened, var w, var h) = Core.Glass.Backdrop.Soften(pixels, width, height);
                var picture = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, _softened, w * 4);
                picture.Freeze();
                Backdrop.Source = picture;
            }
            Backdrop.Effect = _glass ??= new GlassEffect();
            TintGlass();
            UpdateGlass();
            Backdrop.Visibility = Visibility.Visible;
            Backdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(1, AnimDuration));
        }
        catch (Exception e)
        {
            Log.Error("glass", e);
            DropGlass();
        }
    }

    /// <summary>
    /// The screen behind the open notch: Windows leaves the window out of captures for a moment, which is not visible
    /// on the screen. Slower than a plain picture (it waits for two frames), so not used for opening.
    /// </summary>
    private byte[]? TakeBehind(int x, int y, int width, int height)
    {
        if (!NativeMethods.SetWindowDisplayAffinity(_hwnd, NativeMethods.WDA_EXCLUDEFROMCAPTURE)) return null;
        try
        {
            NativeMethods.DwmFlush();
            NativeMethods.DwmFlush();
            return ScreenPicture.Take(x, y, width, height);
        }
        finally { NativeMethods.SetWindowDisplayAffinity(_hwnd, NativeMethods.WDA_NONE); }
    }

    private void HideGlass()
    {
        if (Backdrop.Visibility != Visibility.Visible) return;
        var fade = new DoubleAnimation(0, AnimDuration);
        fade.Completed += (_, _) => { if (!ViewModel.IsExpanded) DropGlass(); };
        Backdrop.BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>The picture is not kept while the notch is closed.</summary>
    private void DropGlass()
    {
        Backdrop.BeginAnimation(OpacityProperty, null);
        Backdrop.Visibility = Visibility.Collapsed;
        Backdrop.Effect = null;
        Backdrop.Source = null;
        _softened = null;
    }

    private void TintGlass()
    {
        if (_glass == null || _softened == null) return;
        var theme = ThemeService.Current;
        var c = ThemeService.ToColor(theme.Background);
        _glass.Tint = new Point4D(c.R / 255.0, c.G / 255.0, c.B / 255.0, Core.Glass.Backdrop.Tint(_softened, theme));
        _glass.Theme = new Point4D(theme.IsLight ? 1 : 0, 0, 0, 0);
    }

    private void UpdateGlass()
    {
        System.Windows.Controls.Canvas.SetLeft(Backdrop, (Pill.ActualWidth - ExpandedWidth) / 2);
        if (_glass == null || Backdrop.Visibility != Visibility.Visible && !ViewModel.IsExpanded) return;
        _glass.Frame = new Point4D(ExpandedWidth, ExpandedHeight, Pill.ActualWidth, Pill.ActualHeight);
        _glass.Pointer = _glass.Pointer with { W = Pill.CornerRadius.BottomLeft };
    }

    private void PointGlass(Point p, bool over)
    {
        if (_glass == null || !ViewModel.IsExpanded) return;
        _glass.Pointer = new Point4D(p.X, p.Y, over ? 1 : 0, Pill.CornerRadius.BottomLeft);
    }
}
