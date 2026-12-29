using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Notchwick.Core.Clocks;
using Notchwick.Services;

namespace Notchwick.Notch;

/// <summary>The clocks outside their tab: the time in the closed notch, and the wide notch that tells what is due.</summary>
public partial class NotchWindow
{
    public const double AlarmWidth = 430, AlarmHeight = 76;
    private const double ClockWidth = 216, ClockHeight = 30, LastWidth = 236, LastHeight = 36;

    private MiniClock? _clock;
    private bool _alarming;

    /// <summary>A button of the announcement was pressed.</summary>
    public event Action<Answer?>? Answered;

    private double ClosedWidth => _clock == null ? CollapsedWidth : _clock.IsLast ? LastWidth : ClockWidth;

    // ---- the closed notch ----

    /// <summary>The running clock, about once a second; null when there is none.</summary>
    public void ShowClock(MiniClock? clock)
    {
        var before = _clock;
        _clock = clock;
        if (clock != null)
        {
            MiniName.Text = clock.Name;
            MiniTime.Show(clock.Text, clock.Value);
            MiniRingArea.Visibility = clock.Colour == null ? Visibility.Visible : Visibility.Collapsed;
            MiniDot.Visibility = clock.Colour == null ? Visibility.Collapsed : Visibility.Visible;
            if (clock.Colour is { } colour) MiniDot.Fill = new SolidColorBrush(colour);
            MiniArc.Data = clock.Share < 0.002 ? null : MiniRing(Math.Min(clock.Share, 0.9999));
        }
        if ((before == null) != (clock == null) || before?.IsLast != clock?.IsLast) UpdateMini();
    }

    private static Geometry MiniRing(double share)
    {
        const double r = 6;
        var (x, y) = TimerDial.PointAt(share, r);
        var arc = new StreamGeometry();
        using (var g = arc.Open())
        {
            g.BeginFigure(new Point(8, 8 - r), false, false);
            g.ArcTo(new Point(8 + x, 8 + y), new Size(r, r), 0, share > 0.5, SweepDirection.Clockwise, true, false);
        }
        arc.Freeze();
        return arc;
    }

    /// <summary>With music or a call the place on the left is taken: then only the time, on the right.</summary>
    private void PlaceClock(bool alone)
    {
        var on = _clock != null;
        MiniClockInfo.Visibility = on && alone ? Visibility.Visible : Visibility.Collapsed;
        MiniTime.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        MiniMic.Margin = new Thickness(on ? 6 : 0, 0, 0, 0);
        MiniTime.FontSize = _clock?.IsLast == true ? 15 : 12.5;
    }

    // ---- something is due ----

    /// <summary>
    /// The notch widens and shows it, whatever it was doing, also over a full-screen app, until it is answered or its
    /// time is over (null).
    /// </summary>
    public void ShowAnnouncement(Announcement? a)
    {
        if (a == null) { EndAnnouncement(); return; }

        (AlarmTitle.Text, AlarmText.Text) = (a.Title, a.Text);
        AlarmButtons.Children.Clear();
        foreach (var answer in a.Answers)
        {
            var button = new Button
            {
                Content = answer.Label, Height = 36, FontSize = 12.5, Margin = new Thickness(8, 0, 0, 0),
                Style = (Style)FindResource(answer.Look switch { AnswerLook.Go => "GoButton", AnswerLook.Pause => "PauseButton", _ => "PillButton" }),
            };
            if (answer.Look == AnswerLook.Go && answer.Run == null) button.Tag = null; // merely closes it: nothing starts
            button.Click += (_, _) => Answered?.Invoke(answer);
            AlarmButtons.Children.Add(button);
        }
        if (a.Colour is { } colour) AlarmBell.Stroke = Halo.BorderBrush = new SolidColorBrush(colour);
        else
        {
            AlarmBell.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "AccentBrush");
            Halo.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        }
        Swing(a.Rings);
        if (a.Colour != null) Nod();

        if (_alarming) return; // the next one, right after another
        _alarming = true;
        _dropGeneration++; // a hiding or falling drop stops here
        if (ViewModel.IsExpanded) SetExpanded(false);
        if (_osdShowing) EndVolume(animateBack: false);
        if (_notifying) StopNotifications(animateBack: false, clearQueue: false);
        if (!IsVisible || _suppressed)
        {
            // Full screen: the notch was pulled up into the edge. It comes out again just for this.
            Pill.BeginAnimation(WidthProperty, null);
            Pill.BeginAnimation(HeightProperty, null);
            (Pill.Width, Pill.Height) = (CollapsedWidth, 0);
            Show(); // ShowActivated is false: never takes focus from the app
        }
        Topmost = false; Topmost = true;
        Mini.Visibility = Visibility.Collapsed;
        AnimatePill(AlarmWidth, AlarmHeight, 26);
        Announce.Visibility = Visibility.Visible;
        Announce.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, AnimDuration) { BeginTime = TimeSpan.FromMilliseconds(120) });
    }

    private void EndAnnouncement()
    {
        if (!_alarming) return;
        _alarming = false;
        _insideSince = null; // the pointer is still on the button: closing must not open the notch at once
        _waitsForLeaving = true;
        Swing(false);
        Announce.BeginAnimation(OpacityProperty, null);
        Announce.Opacity = 0;
        Announce.Visibility = Visibility.Collapsed;
        Mini.BeginAnimation(OpacityProperty, null);
        Mini.Opacity = 1;
        if (_suppressed) { DropAway(); return; }
        if (_notifyQueue.Count > 0) { NextNotification(); return; } // arrived meanwhile
        AnimatePill(ClosedWidth, CollapsedHeight, Math.Ceiling(CollapsedHeight / 2));
        Mini.Visibility = Visibility.Visible;
    }

    /// <summary>While it rings the bell swings and the edge of the notch glows in the accent colour.</summary>
    private void Swing(bool on)
    {
        var turn = (RotateTransform)AlarmBell.RenderTransform;
        turn.BeginAnimation(RotateTransform.AngleProperty, null);
        Halo.BeginAnimation(OpacityProperty, null);
        Halo.Opacity = 0;
        if (!on) return;
        if (!SystemParameters.ClientAreaAnimation) { Halo.Opacity = 0.8; return; }
        Halo.Opacity = 0;
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        turn.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-16, 16, TimeSpan.FromMilliseconds(500))
        { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease });
        Halo.BeginAnimation(OpacityProperty, new DoubleAnimation(0.15, 1, TimeSpan.FromMilliseconds(750))
        { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease });
    }

    /// <summary>For what is told once: the edge is lit and the bell swings a few times.</summary>
    private void Nod()
    {
        Halo.Opacity = 0.9;
        if (!SystemParameters.ClientAreaAnimation) return;
        var swing = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(250) };
        double[] angles = [14, -12, 9, -6, 3, 0];
        for (var i = 0; i < angles.Length; i++)
            swing.KeyFrames.Add(new EasingDoubleKeyFrame(angles[i], TimeSpan.FromMilliseconds(170 * (i + 1)), new SineEase { EasingMode = EasingMode.EaseInOut }));
        ((RotateTransform)AlarmBell.RenderTransform).BeginAnimation(RotateTransform.AngleProperty, swing);
    }

    /// <summary>After an answer the pointer has to leave the notch once before resting on it opens it again.</summary>
    private bool _waitsForLeaving;
}
