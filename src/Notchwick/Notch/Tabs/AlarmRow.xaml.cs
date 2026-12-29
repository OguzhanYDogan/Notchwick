using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Notchwick.Core.Clocks;

namespace Notchwick.Notch.Tabs;

/// <summary>
/// An alarm in the list. Its end lifts a hair under the pointer; at the right end the row rolls back like a carpet from
/// the bin, which deletes when held for a second: an arc fills round it, then the row rolls up whole.
/// </summary>
public partial class AlarmRow : UserControl
{
    private const double OpensWithin = 24, HoldSeconds = 1;

    private double _length, _speed, _arc, _arcSpeed, _press = 1, _pressSpeed;
    private bool _open, _hold, _deleted, _drawing;
    private double _held;
    private TimeSpan _last;

    public AlarmRow()
    {
        InitializeComponent();
        Root.MouseMove += (_, e) => Point(e.GetPosition(Root).X);
        Root.MouseLeave += (_, _) => { _open = false; Release(); };
        Bin.MouseLeftButtonDown += (_, e) => { if (_open) Hold(); e.Handled = true; };
        Bin.MouseLeftButtonUp += (_, _) => Release();
        Bin.MouseLeave += (_, _) => Release();
        Bin.GotKeyboardFocus += (_, _) => { _open = true; Follow(); };
        Bin.LostKeyboardFocus += (_, _) => { _open = false; Release(); };
        Bin.KeyDown += (_, e) => { if (e.Key is Key.Space or Key.Enter) { e.Handled = true; if (!e.IsRepeat) Hold(); } };
        Bin.KeyUp += (_, _) => Release();
        SizeChanged += (_, _) => Draw();
        Unloaded += (_, _) => { if (!_deleted) (_open, _hold, _length, _speed, _arc) = (false, false, 0, 0, 0); };
        Loaded += (_, _) => Draw();
    }

    private void Point(double x)
    {
        // Only the right end opens it, so the switch beside it can be used in peace.
        _open = ActualWidth - x < (_open ? RolledSheet.Open + 8 : OpensWithin);
        Follow();
    }

    private void Hold()
    {
        if (_deleted) return;
        (_hold, _held) = (true, 0);
        Can.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "DangerBrush");
        Follow();
    }

    private void Release()
    {
        _hold = false;
        Can.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "SubTextBrush");
        Follow();
    }

    private double Goal => _open ? RolledSheet.Open : IsMouseOver ? RolledSheet.Hint : 0;

    private void Follow()
    {
        if (_drawing || !IsVisible) return;
        _drawing = true;
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return; // WPF can raise this twice for one frame
        var seconds = _last == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (now - _last).TotalSeconds);
        _last = now;
        var moving = Step(seconds);
        Draw();
        if (moving && IsVisible) return;
        _drawing = false;
        CompositionTarget.Rendering -= OnFrame;
        if (_deleted) Remove();
    }

    private static bool Spring(ref double value, ref double speed, double goal, double stiffness, double damping, double dt)
    {
        speed += ((goal - value) * stiffness - speed * damping) * dt;
        value += speed * dt;
        if (Math.Abs(goal - value) > 0.002 || Math.Abs(speed) > 0.02) return true;
        (value, speed) = (goal, 0);
        return false;
    }

    /// <summary>False once everything rests.</summary>
    private bool Step(double seconds)
    {
        if (_hold) _held += seconds;
        if (_held >= HoldSeconds && _hold) (_deleted, _hold, _open, _speed, IsHitTestVisible) = (true, false, false, 120, false);
        var filled = _deleted ? 1 : _hold ? Math.Min(1, _held / HoldSeconds) : 0;
        if (!SystemParameters.ClientAreaAnimation) // animations are off in Windows: no movement, but still a second to hold
        {
            (_length, _arc, _press) = (_deleted ? ActualWidth : Goal, filled, 1);
            return _hold;
        }
        const int parts = 6;
        var dt = seconds / parts;
        var moving = false;
        for (var i = 0; i < parts; i++)
        {
            moving = false;
            if (_deleted) { _speed += 2600 * dt; _length += _speed * dt; }
            else
            {
                moving |= Spring(ref _length, ref _speed, Goal, 210, 19, dt);
                if (_length < 0) (_length, _speed) = (0, 0);
            }
            moving |= Spring(ref _arc, ref _arcSpeed, filled, _hold ? 520 : 190, _hold ? 30 : 13, dt);
            moving |= Spring(ref _press, ref _pressSpeed, _hold ? 0.86 : 1, 420, 17, dt);
        }
        return _deleted ? _length < ActualWidth : moving || _hold;
    }

    private void Draw()
    {
        if (ActualWidth <= 0) return;
        var sheet = _length < 0.2 ? null : new RolledSheet(ActualWidth, _length, _deleted);
        End.Show(sheet, _deleted);
        // The row ends where the sheet leaves the floor; the floor begins there.
        Row.Clip = sheet == null ? null : new RectangleGeometry(new Rect(-4, -4, Math.Max(0, sheet.Fold + sheet.Blend + 4), ActualHeight + 12));
        Floor.Opacity = sheet?.Bigness ?? 0;
        Floor.Clip = sheet == null ? null : new RectangleGeometry(new Rect(sheet.Fold, 0, ActualWidth - sheet.Fold, ActualHeight));
        BinScale.ScaleX = BinScale.ScaleY = _press;
        Progress.Data = Arc(Math.Clamp(_arc, 0, 0.9999));
    }

    private static Geometry? Arc(double share)
    {
        const double r = 14.4;
        if (share < 0.004) return null;
        var (x, y) = TimerDial.PointAt(share, r);
        var arc = new StreamGeometry();
        using (var g = arc.Open())
        {
            g.BeginFigure(new Point(0, -r), false, false);
            g.ArcTo(new Point(x, y), new Size(r, r), 0, share > 0.5, SweepDirection.Clockwise, true, false);
        }
        arc.Freeze();
        return arc;
    }

    /// <summary>Rolled up: the rows below move into its place, then it is really gone.</summary>
    private void Remove()
    {
        Root.Visibility = Visibility.Hidden;
        var row = (AlarmRowModel)DataContext;
        if (!SystemParameters.ClientAreaAnimation || !IsVisible) { row.Delete(); return; }
        var time = TimeSpan.FromMilliseconds(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var shrink = new DoubleAnimation(0, time) { EasingFunction = ease };
        shrink.Completed += (_, _) => row.Delete();
        BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(0), time) { EasingFunction = ease });
        BeginAnimation(HeightProperty, shrink);
    }
}
