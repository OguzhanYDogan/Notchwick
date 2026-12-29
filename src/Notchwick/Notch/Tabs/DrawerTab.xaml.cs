using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

/// <summary>
/// The file drawer. One plate of glass is the send button, then the QR code, then the start of the progress ring and
/// at the end the tick; it moves between these places instead of being replaced.
/// </summary>
public partial class DrawerTab : UserControl
{
    private static readonly DependencyProperty PlateRadiusProperty = DependencyProperty.Register("PlateRadius", typeof(double), typeof(DrawerTab),
        new PropertyMetadata(24.0, (d, e) => ((DrawerTab)d).Plate.CornerRadius = new CornerRadius((double)e.NewValue)));

    private static readonly Rect ButtonPlace = new(0, 162, 532, 48), CodePlace = new(32, 12, 184, 184), DiscPlace = new(64, 44, 120, 120);

    private readonly DrawerViewModel _vm;
    private readonly SolidColorBrush _plateColour = new();
    private DrawerPhase _shown;
    private bool _placed;

    public DrawerTab(DrawerViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        Plate.Background = _plateColour;
        Ring.Completed += vm.Finish;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DrawerViewModel.Phase) or nameof(DrawerViewModel.IsOver) or nameof(DrawerViewModel.IsEmpty)) Show();
        };
        ThemeService.Changed += () => ColourPlate(TimeSpan.Zero);
        IsVisibleChanged += (_, _) => { vm.IsWatched = IsVisible; Show(); };
        Loaded += (_, _) => Show();
        Show();
    }

    private bool Animate => _placed && IsVisible && SystemParameters.ClientAreaAnimation;

    private void Show()
    {
        var phase = _vm.Phase;
        var files = phase is DrawerPhase.Files or DrawerPhase.Failed;
        var empty = files && _vm.IsEmpty;
        var over = _vm.IsOver;

        Fade(Header, files && !empty && !over);
        Fade(Scroller, files && !empty, over ? 0.12 : 1);
        Fade(Empty, empty || over);
        Fade(FailBar, phase == DrawerPhase.Failed && !empty && !over);
        Fade(CodeSide, phase == DrawerPhase.Code && !over, delay: 0.15);
        Fade(SendingSide, phase == DrawerPhase.Sending, delay: 0.15);
        Fade(DoneSide, phase == DrawerPhase.Done && !over, delay: 0.15);
        ShowDrop(over);

        // The ring takes over once the plate has become its middle, and gives the disc back at the end.
        var button = phase == DrawerPhase.Files && !empty;
        var ring = phase == DrawerPhase.Sending;
        Fade(Plate, (button || phase is DrawerPhase.Code or DrawerPhase.Done) && !over, delay: ring ? 0.4 : 0);
        Fade(Ring, ring, delay: ring ? 0.36 : 0.1);
        Plate.Cursor = button ? Cursors.Hand : null;
        Fade(SendLabel, phase is DrawerPhase.Files or DrawerPhase.Failed);
        Fade(CodeImage, phase == DrawerPhase.Code, delay: 0.3);

        if (phase != _shown || !_placed)
        {
            var (place, radius) = phase switch
            {
                DrawerPhase.Code => (CodePlace, 34.0),
                DrawerPhase.Sending or DrawerPhase.Done => (DiscPlace, 60.0),
                _ => (ButtonPlace, 24.0),
            };
            MovePlate(place, radius);
            var fromFiles = _shown is DrawerPhase.Files or DrawerPhase.Failed;
            _shown = phase;
            ColourPlate(TimeSpan.FromSeconds(0.3));
            DrawTick(phase == DrawerPhase.Done);
            if (fromFiles && phase == DrawerPhase.Code) GatherCards();
            else if (files) ReleaseCards();
        }
        if (ring) { if (!_ringing) Ring.Start(_vm.ReadRing); }
        else Ring.Stop();
        _ringing = ring;
        _placed = IsLoaded;
    }

    private bool _ringing;

    private void Fade(UIElement element, bool visible, double opacity = 1, double delay = 0)
    {
        element.IsHitTestVisible = visible && opacity == 1 && element != Empty && element != Ring;
        var target = visible ? opacity : 0;
        if (!Animate)
        {
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = target;
            return;
        }
        // A fresh start is only needed for a new target: otherwise a second change would restart the delay.
        if (element.GetValue(FadeTargetProperty) is double now && now == target) return;
        element.SetValue(FadeTargetProperty, target);
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(target, TimeSpan.FromSeconds(0.22)) { BeginTime = TimeSpan.FromSeconds(delay) });
    }

    private static readonly DependencyProperty FadeTargetProperty = DependencyProperty.RegisterAttached("FadeTarget", typeof(double), typeof(DrawerTab), new PropertyMetadata(double.NaN));

    private void MovePlate(Rect place, double radius)
    {
        void Go(IAnimatable on, DependencyProperty property, double to)
        {
            if (!Animate) { on.BeginAnimation(property, null); ((DependencyObject)on).SetValue(property, to); return; }
            // Growing, a little too far is a spring; shrinking, it could end below zero, but 60 px leaves room.
            on.BeginAnimation(property, new DoubleAnimation(to, TimeSpan.FromSeconds(0.55)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.28 } });
        }
        Go(Plate, Canvas.LeftProperty, place.X);
        Go(Plate, Canvas.TopProperty, place.Y);
        Go(Plate, WidthProperty, place.Width);
        Go(Plate, HeightProperty, place.Height);
        Go(this, PlateRadiusProperty, radius);
    }

    private void ColourPlate(TimeSpan time)
    {
        var colour = _vm.Phase switch
        {
            DrawerPhase.Code => Colors.White, // whatever the theme: a camera needs dark on light
            DrawerPhase.Sending => ((SolidColorBrush)FindResource("GlassTileBrush")).Color,
            _ => ((SolidColorBrush)FindResource("AccentBrush")).Color,
        };
        _plateColour.BeginAnimation(SolidColorBrush.ColorProperty, Animate && time > TimeSpan.Zero ? new ColorAnimation(colour, time) : null);
        if (!Animate || time == TimeSpan.Zero) _plateColour.Color = colour;
    }

    private void DrawTick(bool visible)
    {
        Tick.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, null);
        Tick.Opacity = visible ? 1 : 0;
        Tick.StrokeDashOffset = visible && !Animate ? 0 : 20;
        if (visible && Animate)
            Tick.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(0.4)) { BeginTime = TimeSpan.FromSeconds(0.15), EasingFunction = new CubicEase() });
    }

    private void ShowDrop(bool over)
    {
        EmptyTitle.Text = over ? "Bırakın, çekmeceye girsin" : "Dosyaları buraya bırakın";
        EmptyText.Visibility = over ? Visibility.Collapsed : Visibility.Visible;
        EmptyIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, over ? "AccentBrush" : "SubTextBrush");
        Fade(DropGlow, over);
        Fade(DropLine, !over);
        var scale = (ScaleTransform)Empty.RenderTransform;
        var to = over ? 1.012 : 1;
        var grow = Animate ? new DoubleAnimation(to, TimeSpan.FromSeconds(0.35)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut } } : null;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        if (grow == null) scale.ScaleX = scale.ScaleY = to;
    }

    // ---- cards ----

    private static (ScaleTransform Scale, TranslateTransform Move) CardTransforms(FrameworkElement card)
    {
        if (card.RenderTransform is TransformGroup { Children: [ScaleTransform s, TranslateTransform m] }) return (s, m);
        var (scale, move) = (new ScaleTransform(), new TranslateTransform());
        card.RenderTransform = new TransformGroup { Children = { scale, move } };
        return (scale, move);
    }

    /// <summary>A new card drops in from above.</summary>
    private void Card_Loaded(object sender, RoutedEventArgs e)
    {
        var card = (FrameworkElement)sender;
        var (scale, move) = CardTransforms(card);
        if (!IsVisible || !SystemParameters.ClientAreaAnimation || card.Tag != null) return;
        card.Tag = true; // loaded again each time the tab is shown
        var time = TimeSpan.FromSeconds(0.45);
        var ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-50, 0, time) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.6, 1, time) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.6, 1, time) { EasingFunction = ease });
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2)));
    }

    private IEnumerable<FrameworkElement> CardViews()
    {
        for (var i = 0; i < CardList.Items.Count; i++)
            if (CardList.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement c && VisualTreeHelper.GetChildrenCount(c) > 0
                && VisualTreeHelper.GetChild(c, 0) is FrameworkElement card) yield return card;
    }

    /// <summary>The cards flow into the plate, one after the other.</summary>
    private void GatherCards()
    {
        if (!Animate) return;
        // The list fades last, once they are inside.
        Scroller.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(0.2)) { BeginTime = TimeSpan.FromSeconds(0.45) });
        var into = new Point(CodePlace.X + CodePlace.Width / 2, CodePlace.Y + CodePlace.Height / 2);
        var delay = 0.0;
        foreach (var card in CardViews())
        {
            var at = card.TranslatePoint(new Point(card.ActualWidth / 2, card.ActualHeight / 2), this);
            if (at.X < -60 || at.X > ActualWidth + 60) continue; // scrolled out of sight
            var (scale, move) = CardTransforms(card);
            DoubleAnimation Go(double to, double seconds = 0.45) => new(to, TimeSpan.FromSeconds(seconds))
            {
                BeginTime = TimeSpan.FromSeconds(delay),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
            };
            move.BeginAnimation(TranslateTransform.XProperty, Go(into.X - at.X));
            move.BeginAnimation(TranslateTransform.YProperty, Go(into.Y - at.Y));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Go(0.12));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Go(0.12));
            card.BeginAnimation(OpacityProperty, Go(0));
            delay += 0.05;
        }
    }

    private void ReleaseCards()
    {
        foreach (var card in CardViews())
        {
            var (scale, move) = CardTransforms(card);
            foreach (var property in new[] { TranslateTransform.XProperty, TranslateTransform.YProperty }) move.BeginAnimation(property, null);
            foreach (var property in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) scale.BeginAnimation(property, null);
            card.BeginAnimation(OpacityProperty, null);
        }
    }

    private void Scroller_Wheel(object sender, MouseWheelEventArgs e)
    {
        Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset - e.Delta * 0.7);
        e.Handled = true;
    }

    private void Plate_Click(object sender, MouseButtonEventArgs e)
    {
        if (_vm.Phase == DrawerPhase.Files) _vm.SendCommand.Execute(null);
    }
}
