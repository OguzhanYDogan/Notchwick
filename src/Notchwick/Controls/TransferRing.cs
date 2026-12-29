using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Notchwick.Core.Drawer;
using Notchwick.Effects;
using Notchwick.Services;

namespace Notchwick.Controls;

/// <summary>What the ring shows right now.</summary>
/// <param name="Glyphs">The icon of each file, in the layout's order.</param>
/// <param name="Done">Share of all bytes sent.</param>
/// <param name="Finished">Everything arrived.</param>
public sealed record RingInput(RingLayout Layout, IReadOnlyList<string> Glyphs, double Done, bool Finished);

/// <summary>
/// The progress of a transfer as a ring of glass (see Ring.hlsl). Asks for the state on every frame, and draws frames
/// only while it is on screen between <see cref="Start"/> and the end.
/// </summary>
public sealed class TransferRing : FrameworkElement
{
    public const double Size = 220;
    private readonly RingEffect? _effect;
    private Func<RingInput?>? _read;
    private RingMotion _motion = new(false);
    private RingInput? _input;
    private bool _drawing;
    private TimeSpan _last;
    private (int, int, double, double) _drawn;

    /// <summary>The end has played; the ring is now a filled disc.</summary>
    public event Action? Completed;

    public TransferRing()
    {
        Width = Height = Size;
        IsHitTestVisible = false;
        if (ShaderSupport.IsAvailable) Effect = _effect = new RingEffect();
        IsVisibleChanged += (_, _) => Follow();
        ThemeService.Changed += InvalidateVisual;
    }

    public void Start(Func<RingInput?> read)
    {
        _read = read;
        _input = null;
        _motion = new RingMotion(SystemParameters.ClientAreaAnimation); // false: animations are off in Windows
        Follow();
    }

    public void Stop()
    {
        _read = null;
        Follow();
    }

    private void Follow()
    {
        var draw = _read != null && IsVisible;
        if (draw == _drawing) return;
        _drawing = draw;
        _last = TimeSpan.Zero;
        if (draw) CompositionTarget.Rendering += OnFrame;
        else CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return; // WPF can raise this twice for one frame
        var seconds = _last == TimeSpan.Zero ? 1 / 60.0 : (now - _last).TotalSeconds;
        _last = now;
        if (_read?.Invoke() is not { } input) return;
        _input = input;
        _motion.Step(seconds, input.Layout, input.Done, input.Finished);
        Update();
        if (!_motion.IsComplete) return;
        Stop();
        Completed?.Invoke();
    }

    private int Percent => (int)Math.Floor(_motion.Shown * 100 + 0.02);

    private void Update()
    {
        var drawn = (Percent, _motion.File, _motion.IconFade, _effect == null ? _motion.Place + _motion.Fill : Math.Min(1, _motion.Fill * 4));
        if (drawn != _drawn) { _drawn = drawn; InvalidateVisual(); }
        if (_effect == null || _input == null) return;

        var angle = _motion.Place * Math.Tau;
        var light = -2.2 + 0.3 * Math.Sin(angle); // from the upper left, wandering a little
        var marks = _input.Layout.Marks;
        double Mark(int i) => i < marks.Count ? marks[i] : 0;
        var accent = ThemeService.ToColor(ThemeService.Accent.Color);
        _effect.State = new Point4D(_motion.Place, _motion.Stretch, _motion.Merge, _motion.Grown);
        _effect.Look = new Point4D(_motion.Fill, ThemeService.Current.IsLight ? 1 : 0, marks.Count > 0 ? 1 : 0, Size);
        _effect.Turn = new Point4D(Math.Sin(angle), Math.Cos(angle), Math.Cos(light), Math.Sin(light));
        _effect.Accent = new Point4D(accent.R / 255.0, accent.G / 255.0, accent.B / 255.0, 0);
        _effect.Marks1 = new Point4D(Mark(0), Mark(1), Mark(2), Mark(3));
        _effect.Marks2 = new Point4D(Mark(4), Mark(5), Mark(6), Mark(7));
        _effect.Marks3 = new Point4D(Mark(8), Mark(9), Mark(10), Mark(11));
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Size, Size)); // the effect covers what is drawn
        if (_input == null) return;
        if (_effect == null) DrawPlain(dc);
        var visible = 1 - Math.Min(1, _motion.Fill * 4);
        var fade = _motion.IconFade;
        if (fade < 1) Write(dc, Glyph(_motion.PreviousFile), "IconFont", 30, 94, (1 - fade) * visible);
        Write(dc, Glyph(_motion.File), "IconFont", 24 + 6 * fade, 94, fade * visible);
        Write(dc, $"%{Percent}", "UiFont", 23, 129, visible);
    }

    private string Glyph(int file) => _input!.Glyphs[Math.Min(file, _input.Glyphs.Count - 1)];

    private void Write(DrawingContext dc, string text, string font, double size, double middle, double opacity)
    {
        if (opacity <= 0) return;
        var weight = font == "UiFont" ? FontWeights.SemiBold : FontWeights.Normal;
        var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface((FontFamily)FindResource(font), FontStyles.Normal, weight, FontStretches.Normal), size,
            (Brush)FindResource("TextBrush"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.PushOpacity(opacity);
        dc.DrawText(t, new Point((Size - t.Width) / 2, middle - t.Height / 2));
        dc.Pop();
    }

    /// <summary>For computers without shaders.</summary>
    private void DrawPlain(DrawingContext dc)
    {
        var middle = new Point(Size / 2, Size / 2);
        var accent = (Brush)FindResource("AccentBrush");
        dc.DrawEllipse(null, new Pen((Brush)FindResource("Overlay33Brush"), 10), middle, 84, 84);
        var angle = Math.Min(_motion.Place, 0.9999) * Math.Tau;
        if (angle > 0.01)
        {
            var arc = new StreamGeometry();
            using (var g = arc.Open())
            {
                g.BeginFigure(new Point(middle.X, middle.Y - 84), false, false);
                g.ArcTo(new Point(middle.X + 84 * Math.Sin(angle), middle.Y - 84 * Math.Cos(angle)), new Size(84, 84), 0,
                    angle > Math.PI, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, new Pen(accent, 10) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, arc);
        }
        dc.PushOpacity(_motion.Fill);
        dc.DrawEllipse(accent, null, middle, 56, 56);
        dc.Pop();
    }
}
