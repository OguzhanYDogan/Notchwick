using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Notchwick.Core.Motion;
using Notchwick.Effects;
using Notchwick.Services;

namespace Notchwick.Controls;

/// <summary>
/// A grid with up to two glass lenses over its content (see LensEffect). They move on springs and bend what is under
/// them; frames are drawn only while something moves. The owner says where the lenses belong in <see cref="Place"/>.
/// </summary>
public sealed class LensHost : Grid
{
    /// <summary>One lens: springs for its centre and for being pressed, and its size at rest.</summary>
    public sealed class Lens(double stiffness, double damping, double zoom, double fullSpeed)
    {
        internal readonly Spring X = new(stiffness, damping), Y = new(stiffness, damping), Press = new(300, 22);

        /// <summary>Where it is now.</summary>
        public Point Center => new(X.Value, Y.Value);
        public double HalfWidth { get; set; }
        public double HalfHeight { get; set; }
        public bool Visible { get; set; }
        /// <summary>Of the flat lens only; 0 makes its ends round.</summary>
        public double Corner { get; set; }
        /// <summary>
        /// Set for a column that stands on this height: only its upper end moves, half as fast as its centre says, and
        /// it neither magnifies nor stretches. <see cref="HalfHeight"/> is then not used.
        /// </summary>
        public double? Floor { get; set; }
        /// <summary>Added to the height it is drawn at, without movement (scrolling).</summary>
        public double Shift { get; set; }

        public void MoveTo(double x, double y) => (X.Target, Y.Target) = (x, y);
        /// <summary>There at once: what it lies on has its own movement.</summary>
        public void Put(double x, double y) { X.Snap(x); Y.Snap(y); }
        public void SetPressed(bool pressed) => Press.Target = pressed ? 1 : 0;

        internal void Snap() { X.Snap(X.Target); Y.Snap(Y.Target); Press.Snap(Press.Target); }
        internal bool Step(double seconds) => X.Step(seconds) | Y.Step(seconds) | Press.Step(seconds);

        /// <summary>Size and movement for the shader: a moving lens stretches along its way and thins across it.</summary>
        internal (Point4D Shape, Point4D Move) Draw()
        {
            if (!Visible) return default;
            var press = Math.Clamp(Press.Value, 0, 1.3);
            var velocity = new Vector(X.Velocity, Y.Velocity) / fullSpeed;
            if (velocity.Length > 1) velocity.Normalize();
            double vx = Math.Abs(velocity.X), vy = Math.Abs(velocity.Y);
            if (Floor is { } floor)
                return (new Point4D(X.Value, Y.Value, HalfWidth + press, floor - Y.Value), new Point4D(0, velocity.Y, Math.Min(1, velocity.Length), 1));
            // At most 8 px longer, so a wide pill does not swell.
            double w = HalfWidth + press * 3 + Math.Min(HalfWidth * 0.32, 8) * vx - Math.Min(HalfWidth * 0.1, 4) * vy;
            double h = HalfHeight + press * 2 + Math.Min(HalfHeight * 0.32, 6) * vy - Math.Min(HalfHeight * 0.1, 3) * vx;
            return (new Point4D(X.Value, Y.Value + Shift, w, h),
                new Point4D(velocity.X, velocity.Y, Math.Min(1, velocity.Length + 0.18 * press), zoom + (zoom > 1 ? 0.08 * press : 0)));
        }
    }

    private readonly Spring _pointer = new(200, 28);
    private readonly LensEffect? _effect;
    private Point _cursor;
    private bool _drawing, _placed;
    private TimeSpan _last;

    /// <summary>Thick and magnifying: the handle of a slider.</summary>
    public Lens Bead { get; } = new(420, 30, zoom: 1.12, fullSpeed: 700);
    /// <summary>Flat: marks the chosen one of several.</summary>
    public Lens Pill { get; } = new(260, 23, zoom: 1, fullSpeed: 420);
    /// <summary>The pill is not drawn above this height (a scrolling list below a header).</summary>
    public double PillTop { get; set; } = -10;

    /// <summary>Sets the lenses' targets, sizes and visibility; called whenever they may have changed.</summary>
    public Action? Place { get; set; }

    /// <summary>After each drawn frame, for what moves along with a lens.</summary>
    public event Action? Drawn;

    /// <summary>False where shaders do not work: the owner then shows plain stand-ins.</summary>
    public bool HasLenses => _effect != null;

    public LensHost()
    {
        Background = Brushes.Transparent; // the effect covers what is drawn: without this it would shrink to the content
        UseLayoutRounding = true;
        if (ShaderSupport.IsAvailable) Effect = _effect = new LensEffect();
        SizeChanged += (_, _) => Restart();
        IsVisibleChanged += (_, _) => Restart();
        ThemeService.Changed += Draw;
        AddHandler(MouseMoveEvent, new MouseEventHandler((_, e) => Point(e.GetPosition(this), 1)), handledEventsToo: true);
        MouseLeave += (_, _) => Point(_cursor, 0);
    }

    private void Point(Point cursor, double light)
    {
        _cursor = cursor;
        _pointer.Target = light;
        if (!Follow()) Draw();
    }

    /// <summary>The next <see cref="Move"/> puts the lenses in place without movement.</summary>
    public void Reset() => _placed = false;

    private void Restart() { Reset(); Move(); }

    /// <summary>Asks for the targets and moves the lenses there.</summary>
    public void Move()
    {
        if (!IsVisible || ActualWidth <= 0 || Place == null) return;
        Place();
        if (_placed && SystemParameters.ClientAreaAnimation) // otherwise animations are off in Windows
        {
            if (!Follow()) Draw();
            return;
        }
        Bead.Snap();
        Pill.Snap();
        _pointer.Snap(_pointer.Target);
        _placed = true;
        SnapToPixels();
        Draw();
    }

    /// <summary>Starts drawing frames if something has to move; false if nothing does.</summary>
    private bool Follow()
    {
        if (_drawing) return true;
        if (!new[] { Bead.X, Bead.Y, Bead.Press, Pill.X, Pill.Y, Pill.Press, _pointer }.Any(s => s.IsMoving)) return false;
        _drawing = true;
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
        return true;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == _last) return; // WPF can raise this twice for one frame
        var seconds = _last == TimeSpan.Zero ? 1 / 60.0 : (now - _last).TotalSeconds;
        _last = now;
        var moving = Bead.Step(seconds) | Pill.Step(seconds) | _pointer.Step(seconds);
        Draw();
        if (moving && IsVisible) return;
        _drawing = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void Draw()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || !_placed) return;
        if (_effect != null)
        {
            _effect.Frame = new Point4D(ActualWidth, ActualHeight, ThemeService.Current.IsLight ? 1 : 0, PillTop);
            (_effect.Bead, _effect.BeadMove) = Bead.Draw();
            (_effect.Row, _effect.RowMove) = Pill.Draw();
            _effect.Pointer = new Point4D(_cursor.X, _cursor.Y, Math.Clamp(_pointer.Value, 0, 1), Pill.Corner);
        }
        Drawn?.Invoke();
    }

    /// <summary>
    /// The effect redraws the text as a picture: off the pixel grid (e.g. at 125 % scaling) it would come out blurred.
    /// </summary>
    private void SnapToPixels()
    {
        if (PresentationSource.FromVisual(this) is not { RootVisual: { } root, CompositionTarget: { } target }) return;
        RenderTransform = Transform.Identity;
        var at = target.TransformToDevice.Transform(TransformToAncestor(root).Transform(new Point()));
        var off = target.TransformFromDevice.Transform(new Vector(Math.Round(at.X) - at.X, Math.Round(at.Y) - at.Y));
        RenderTransform = new TranslateTransform(off.X, off.Y);
    }
}
