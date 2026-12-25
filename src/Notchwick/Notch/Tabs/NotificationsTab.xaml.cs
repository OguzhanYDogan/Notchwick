using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Notchwick.Core.Notifications;

namespace Notchwick.Notch.Tabs;

public partial class NotificationsTab : UserControl
{
    // Length of the ring's stroke in dash units (stroke thicknesses): π × (40 − 2.5) / 2.5. The 40 px ring fits
    // the shortest row (title only, about 50 px).
    private static readonly double RingDash = Math.PI * 37.5 / 2.5;

    private readonly NotificationsViewModel _vm;
    private Grid? _host;          // row being pressed or swiped
    private Point _start;
    private bool _swiping;
    private bool _wasPinned;

    public NotificationsTab(NotificationsViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        IsVisibleChanged += (_, e) => { if (e.NewValue is true) vm.Refresh(); };
        vm.Rows.CollectionChanged += (_, _) => UpdateEmpty();
        UpdateEmpty();
    }

    private void UpdateEmpty() => EmptyText.Visibility = _vm.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    // The host holds two children: [0] the trash layer behind, [1] the row on top.
    private static Grid Back(Grid host) => (Grid)host.Children[0];
    private static Border Row(Grid host) => (Border)host.Children[1];
    /// <summary>
    /// The row's own slide transform. Made here, not in the XAML template: a transform declared in a template is
    /// shared by every row and frozen, so it could not be moved or animated.
    /// </summary>
    private static TranslateTransform Slide(Grid host)
    {
        var row = Row(host);
        if (row.RenderTransform is TranslateTransform { IsFrozen: false } slide) return slide;
        slide = new TranslateTransform();
        row.RenderTransform = slide;
        return slide;
    }

    private void Swipe_Down(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && FindParent<ButtonBase>(d) != null) return; // the ✕ button
        _host = (Grid)sender;
        _start = e.GetPosition(_host);
        _swiping = false;
    }

    private void Swipe_Move(object sender, MouseEventArgs e)
    {
        if (_host == null || sender != _host || e.LeftButton != MouseButtonState.Pressed) return;
        var p = e.GetPosition(_host);
        double dx = p.X - _start.X, dy = p.Y - _start.Y;
        if (!_swiping)
        {
            if (!SwipeToDelete.IsStart(dx, dy)) return;
            _swiping = true;
            _host.CaptureMouse();
            // Keep the notch open while dragging, even when the cursor leaves it.
            if (App.Notch is { } notch) { _wasPinned = notch.Pinned; notch.Pinned = true; }
        }
        var slide = Slide(_host);
        slide.BeginAnimation(TranslateTransform.XProperty, null);
        slide.X = SwipeToDelete.Offset(dx);
        UpdateBack(_host, slide.X);
        e.Handled = true;
    }

    private void Swipe_Up(object sender, MouseButtonEventArgs e)
    {
        if (_host == null || sender != _host) return;
        var host = _host;
        var swiped = _swiping;
        EndDrag();
        if (!swiped) return;
        e.Handled = true;

        var slide = Slide(host);
        if (SwipeToDelete.ShouldDelete(slide.X))
        {
            // Slide the row out, then delete it (from Windows too).
            var row = host.DataContext as NotificationRow;
            var outAnim = new DoubleAnimation(-host.ActualWidth, TimeSpan.FromMilliseconds(160))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            outAnim.Completed += (_, _) => { if (row != null) _vm.RemoveCommand.Execute(row); };
            Animate(host, outAnim);
        }
        else
        {
            Animate(host, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220))
            { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 } });
        }
    }

    /// <summary>Capture lost mid-swipe (e.g. the notch closed): spring back, nothing is deleted.</summary>
    private void Swipe_Lost(object sender, MouseEventArgs e)
    {
        if (!_swiping || sender != _host) return;
        var host = _host!;
        EndDrag();
        Animate(host, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
    }

    /// <summary>Rows are recycled by the virtualizing list: a reused row starts unswiped.</summary>
    private void Swipe_Reset(object sender, DependencyPropertyChangedEventArgs e)
    {
        var host = (Grid)sender;
        var slide = Slide(host);
        slide.BeginAnimation(TranslateTransform.XProperty, null);
        slide.X = 0;
        UpdateBack(host, 0);
    }

    private void EndDrag()
    {
        var host = _host;
        _host = null;
        if (_swiping && App.Notch is { } notch) notch.Pinned = _wasPinned;
        _swiping = false;
        if (host?.IsMouseCaptured == true) host.ReleaseMouseCapture();
    }

    private void Animate(Grid host, DoubleAnimation anim)
    {
        var slide = Slide(host);
        // The trash layer follows the row frame by frame during the animation.
        EventHandler follow = (_, _) => UpdateBack(host, slide.X);
        slide.Changed += follow;
        anim.Completed += (_, _) => { slide.Changed -= follow; UpdateBack(host, slide.X); };
        slide.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    /// <summary>Fills the ring; it turns red once releasing would delete.</summary>
    private static void UpdateBack(Grid host, double offset)
    {
        var back = Back(host);
        back.Width = SwipeToDelete.Threshold; // fixed: the icon sits where a full swipe uncovers it
        var icon = (Grid)back.Children[0];
        var progress = SwipeToDelete.Progress(offset);
        // The row is see-through: show only what it has uncovered.
        var uncovered = Math.Clamp(-offset, 0, back.Width);
        back.Visibility = uncovered > 0 ? Visibility.Visible : Visibility.Hidden;
        back.Clip = new RectangleGeometry(new Rect(back.Width - uncovered, 0, uncovered, Math.Max(host.ActualHeight, 1)));
        var ring = (Ellipse)icon.Children[1];
        ring.StrokeDashArray = [progress * RingDash, 100];
        var armed = SwipeToDelete.ShouldDelete(offset);
        var brush = armed ? "DangerBrush" : "SubTextBrush";
        ring.SetResourceReference(Shape.StrokeProperty, brush);
        ((TextBlock)icon.Children[2]).SetResourceReference(TextBlock.ForegroundProperty, brush);
    }

    private static T? FindParent<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null && d is not T) d = VisualTreeHelper.GetParent(d);
        return d as T;
    }
}
