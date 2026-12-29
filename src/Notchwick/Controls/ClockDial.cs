using System.Windows;
using System.Windows.Media;
using Notchwick.Core.Clocks;
using Notchwick.Services;

namespace Notchwick.Controls;

/// <summary>What the ring of the time tab shows.</summary>
/// <param name="Fill">How far it is filled, 0 to 1.</param>
/// <param name="From">Where the filled part begins (the hour hand of the alarms' dial).</param>
/// <param name="Bead">Size of the bead, 1 when it can be turned.</param>
/// <param name="Segments">Parts of the ring; null for one whole.</param>
/// <param name="Seconds">How far the thin ring inside is filled, 0 to 1; null without one.</param>
/// <param name="Alarms">Places of the alarms on a twelve-hour dial; null when it is no such dial.</param>
public sealed record DialLook(double Fill, double From = 0, double Bead = 0.72, bool Dimmed = false,
    IReadOnlyList<(double From, double To)>? Segments = null, IReadOnlyList<double>? Alarms = null, double? Seconds = null);

/// <summary>
/// The glass ring. Moves softly to what it is told to show and draws frames only while it does. The bead is a lens of
/// the LensHost around it, which follows <see cref="Bead"/>.
/// </summary>
public sealed class ClockDial : FrameworkElement
{
    public const double Size = 184;
    private const double Radius = TimerDial.Radius, TrackWidth = 13, FillWidth = 10;
    private static readonly Point Middle = new(Size / 2, Size / 2);

    private DialLook _look = new(0);
    private double _fill, _from, _bead = 1, _light = 1, _seconds, _inner;
    private bool _drawing, _placed, _held;
    private TimeSpan _last;
    private Geometry? _track, _edge;
    private IReadOnlyList<(double From, double To)>? _trackOf;

    /// <summary>The bead has moved.</summary>
    public event Action? Moved;

    /// <summary>Where the bead is, and its size.</summary>
    public (Point At, double Scale) Bead => (At(_look.Alarms != null ? _from : _from + _fill), _bead);

    /// <summary>The bead of the ring inside, and how much of it is there (it grows in and shrinks away).</summary>
    public (Point At, double Shown) SecondBead => (At(_seconds, TimerDial.SecondRadius), _inner);

    public ClockDial()
    {
        Width = Height = Size;
        IsHitTestVisible = false;
        ThemeService.Changed += InvalidateVisual;
        IsVisibleChanged += (_, _) => { if (!IsVisible) _placed = false; };
    }

    private static Point At(double place, double radius = Radius)
    {
        var (x, y) = TimerDial.PointAt(place, radius);
        return new Point(Middle.X + x, Middle.Y + y);
    }

    /// <param name="held">The bead is under the pointer: follow closely.</param>
    public void Show(DialLook look, bool held = false)
    {
        // Turned past the hour: the ring starts again instead of running back all the way round.
        if (held && Math.Abs(look.Fill - _fill) > 0.5) _fill = look.Fill;
        if (held && look.Seconds is { } s && Math.Abs(s - _seconds) > 0.5) _seconds = s;
        (_look, _held) = (look, held);
        if (!_placed || !SystemParameters.ClientAreaAnimation)
        {
            (_fill, _from, _bead, _light, _placed) = (look.Fill, look.From, look.Bead, look.Dimmed ? 0.45 : 1, IsVisible);
            (_seconds, _inner) = (look.Seconds ?? _seconds, look.Seconds != null ? 1 : 0);
            Draw();
        }
        else if (!_drawing)
        {
            _drawing = true;
            _last = TimeSpan.Zero;
            CompositionTarget.Rendering += OnFrame;
        }
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return; // WPF can raise this twice for one frame
        var seconds = _last == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (now - _last).TotalSeconds);
        _last = now;
        double quick = 1 - Math.Exp(-seconds * (_held ? 42 : 10.5)), soft = 1 - Math.Exp(-seconds * 10.5);
        var turn = _look.From - _from;
        if (_look.Alarms != null) turn -= Math.Round(turn); // the short way round
        var moving = Ease(ref _fill, _look.Fill - _fill, quick, 0.0003) | Ease(ref _from, turn, quick, 0.0003)
            | Ease(ref _bead, _look.Bead - _bead, soft, 0.003) | Ease(ref _light, (_look.Dimmed ? 0.45 : 1) - _light, soft, 0.004)
            | Ease(ref _seconds, (_look.Seconds ?? _seconds) - _seconds, quick, 0.0005) | Ease(ref _inner, (_look.Seconds != null ? 1 : 0) - _inner, soft, 0.004);
        Draw();
        if (moving && IsVisible) return;
        _drawing = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private static bool Ease(ref double value, double left, double share, double close)
    {
        var there = Math.Abs(left) < close;
        value += there ? left : left * share;
        return !there;
    }

    private void Draw()
    {
        InvalidateVisual();
        Moved?.Invoke();
    }

    private static Geometry Arc(double from, double to, double radius = Radius)
    {
        to = Math.Max(to, from + 0.0004);
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(At(from, radius), false, false);
            // In two halves: one arc cannot be a full turn.
            foreach (var place in new[] { (from + to) / 2, to })
                c.ArcTo(At(place, radius), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    private static Pen Round(Brush? brush, double width)
    {
        var pen = new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    private void BuildTrack()
    {
        if (_track != null && ReferenceEquals(_trackOf, _look.Segments)) return;
        if (_track != null && _trackOf != null && _look.Segments != null && _trackOf.SequenceEqual(_look.Segments)) return;
        _trackOf = _look.Segments;
        Geometry Band(double width)
        {
            var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
            if (_trackOf == null)
            {
                group.Children.Add(new EllipseGeometry(Middle, Radius + width / 2, Radius + width / 2));
                group.Children.Add(new EllipseGeometry(Middle, Radius - width / 2, Radius - width / 2));
            }
            else foreach (var (from, to) in _trackOf) group.Children.Add(Arc(from, to).GetWidenedPathGeometry(Round(Brushes.Black, width)).GetOutlinedPathGeometry());
            group.Freeze();
            return group;
        }
        (_track, _edge) = (Band(TrackWidth), Band(TrackWidth - 1));
    }

    protected override void OnRender(DrawingContext dc)
    {
        BuildTrack();
        dc.PushOpacity(_light);
        dc.DrawGeometry((Brush)FindResource("GlassTileBrush"), null, _track);
        dc.DrawGeometry(null, new Pen((Brush)FindResource("GlassBodyEdgeBrush"), 1), _edge);
        if (_fill > 0.001)
        {
            if (_look.Segments == null) Fill(dc, _from, _from + Math.Min(_fill, 0.9999));
            else foreach (var (from, to) in _look.Segments) if (_fill > from) Fill(dc, from, Math.Min(to, _fill));
        }
        dc.Pop();
        if (_inner > 0.004)
        {
            Minutes(dc);
            Seconds(dc);
        }
        if (_look.Alarms == null) return;
        var soft = (Brush)FindResource("SubTextBrush");
        for (var i = 0; i < 12; i++) dc.DrawEllipse(soft, null, At(i / 12.0, 60), i % 3 == 0 ? 1.8 : 1, i % 3 == 0 ? 1.8 : 1);
        var around = new Pen((Brush)FindResource("OnFillBrush"), 2);
        foreach (var place in _look.Alarms) dc.DrawEllipse((Brush)FindResource("TextBrush"), around, At(place), 4.2, 4.2);
    }

    /// <summary>A mark every five minutes, on the glass and on what is filled of it; only while the time is being set.</summary>
    private void Minutes(DrawingContext dc)
    {
        for (var i = 0; i < 12; i++)
        {
            var filled = _fill > 0.001 && i / 12.0 <= _fill + 0.001;
            var size = i % 3 == 0 ? 2.2 : 1.6;
            dc.PushOpacity(_inner * (filled ? 0.7 : 1));
            dc.DrawEllipse((Brush)FindResource(filled ? "OnFillBrush" : "SubTextBrush"), null, At(i / 12.0), size, size);
            dc.Pop();
        }
    }

    /// <summary>A thin line with a mark every five seconds.</summary>
    private void Seconds(DrawingContext dc)
    {
        const double radius = TimerDial.SecondRadius;
        dc.PushOpacity(_inner);
        dc.DrawEllipse(null, new Pen((Brush)FindResource("Overlay33Brush"), 2), Middle, radius, radius);
        if (_seconds > 0.001) dc.DrawGeometry(null, Round((Brush)FindResource("AccentBrush"), 3), Arc(0, Math.Min(_seconds, 0.9999), radius));
        for (var i = 0; i < 12; i++)
        {
            var size = i % 3 == 0 ? 2.2 : 1.6;
            dc.DrawEllipse((Brush)FindResource(i / 12.0 <= _seconds + 0.001 && _seconds > 0.001 ? "AccentBrush" : "SubTextBrush"), null, At(i / 12.0, radius), size, size);
        }
        dc.Pop();
    }

    private void Fill(DrawingContext dc, double from, double to)
    {
        var arc = Arc(from, to);
        dc.DrawGeometry(null, Round((Brush)FindResource("AccentBrush"), FillWidth), arc);
        // A line of light along the upper left
        dc.PushTransform(new TranslateTransform(-1, -1.6));
        dc.PushOpacity(0.34);
        dc.DrawGeometry(null, Round(Brushes.White, 2), arc);
        dc.Pop();
        dc.Pop();
    }
}
