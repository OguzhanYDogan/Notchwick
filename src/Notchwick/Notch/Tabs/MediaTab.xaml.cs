using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using Notchwick.Core.Media;

namespace Notchwick.Notch.Tabs;

public partial class MediaTab : UserControl
{
    // Record travel: a sliver shows when it is in the sleeve, three quarters when it is out.
    private const double SlideOut = 88, SleeveSize = 150, CornerRadius = 10;
    // The sleeve and record together are 172 wide when in, 260 when out; shifting them by these keeps them
    // centred in the 268 column, so the sleeve glides to the middle as the record goes in.
    private const double CentreIn = 48, CentreOut = 4;
    private const double LiftAngle = -14, LiftZ = 0.04, ShadowOpacity = 0.65;
    // CSS-like perspective of ~700px for a 150px card: the camera sits 4.67 card widths away.
    private const double CameraDistance = 4.67;
    private static readonly Duration SlideDuration = new(TimeSpan.FromSeconds(1.1));

    private readonly MediaViewModel _vm;
    private readonly VinylSpin _spin = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private TimeSpan _lastFrame;
    private double _angle;
    private bool _rendering, _out, _slideInPending;

    private readonly AxisAngleRotation3D _lift = new(new Vector3D(0, 1, 0), 0);
    private readonly TranslateTransform3D _raise = new();
    private readonly DiffuseMaterial _coverMaterial = new();
    private readonly LinearGradientBrush _edgeLight = new()
    {
        StartPoint = new Point(0, 0.5),
        EndPoint = new Point(1, 0.5),
        GradientStops = { new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.82), new GradientStop(Color.FromArgb(0x24, 255, 255, 255), 1) },
        Opacity = 0,
    };

    public MediaTab(MediaViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        UpdatePlayGlyph();
        // Same press-and-drag + eased movement + wheel as the control panel sliders; no rounded clip.
        Notchwick.Controls.SmoothSlider.Attach(AppVolumeSlider, cornerRadius: 0);
        HookSeekBar();
        BuildSleeve();
        UpdateCover();

        vm.PropertyChanged += OnVmChanged;
        Notchwick.Services.ThemeService.Changed += UpdateCover; // the tile without a cover is drawn in theme colours
        // Hidden (another tab, notch closed): stop drawing frames; shown again: jump straight to the current state.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) Snap();
            else StopRendering();
        };
    }

    private bool ShouldBeOut => _vm.HasSession && _vm.IsPlaying;

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MediaViewModel.IsPlaying):
                UpdatePlayGlyph();
                if (IsVisible) Follow();
                break;
            case nameof(MediaViewModel.HasSession):
                if (IsVisible) Follow();
                break;
            case nameof(MediaViewModel.Cover):
                UpdateCover();
                break;
        }
    }

    private void UpdatePlayGlyph() => PlayButton.Content = _vm.IsPlaying ? "" : "";

    // ---- seeking ----

    /// <summary>Press, drag, release on the progress bar: the bar follows the pointer, the jump happens on release.</summary>
    private void HookSeekBar()
    {
        SeekBar.PreviewMouseLeftButtonDown += (_, e) =>
        {
            SeekBar.CaptureMouse();
            _vm.PreviewSeek(SeekFraction(e));
            e.Handled = true;
        };
        SeekBar.PreviewMouseMove += (_, e) =>
        {
            if (!SeekBar.IsMouseCaptured) return;
            _vm.PreviewSeek(SeekFraction(e));
            e.Handled = true;
        };
        SeekBar.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (!SeekBar.IsMouseCaptured) return;
            var fraction = SeekFraction(e);
            _ = _vm.CommitSeek(fraction); // ends the seek first, so releasing the capture below does not commit twice
            SeekBar.ReleaseMouseCapture();
            e.Handled = true;
        };
        // Capture lost mid-drag (the notch closed, another window took the mouse): go where the bar was left.
        SeekBar.LostMouseCapture += (_, _) =>
        {
            if (_vm.IsSeeking) _ = _vm.CommitSeek(SeekBar.Value);
        };
    }

    private double SeekFraction(MouseEventArgs e)
        => SeekBar.ActualWidth <= 0 ? 0 : Math.Clamp(e.GetPosition(SeekBar).X / SeekBar.ActualWidth, 0, 1);

    // ---- state ----

    /// <summary>Playback started or stopped while the tab is on screen: animate to match.</summary>
    private void Follow()
    {
        var now = _clock.Elapsed;
        if (ShouldBeOut)
        {
            _slideInPending = false;
            SetOut(true, animate: true);
            _spin.RampTo(1, now);
        }
        else
        {
            // Slow to a stop first, then slide back into the sleeve (in the frame loop).
            _spin.RampTo(0, now);
            _slideInPending = _out;
        }
        StartRendering();
    }

    /// <summary>No animation: the tab just became visible, show it as it is now.</summary>
    private void Snap()
    {
        var now = _clock.Elapsed;
        _slideInPending = false;
        SetOut(ShouldBeOut, animate: false);
        // A ramp that started a full spin-up ago is already at speed.
        _spin.RampTo(ShouldBeOut ? 1 : 0, now - VinylSpin.SpinUp);
        if (ShouldBeOut) StartRendering();
    }

    private void SetOut(bool value, bool animate)
    {
        _out = value;
        Animate(RecordSlide, TranslateTransform.XProperty, value ? SlideOut : 0, animate);
        Animate(DeckShift, TranslateTransform.XProperty, value ? CentreOut : CentreIn, animate);
        Animate(_lift, AxisAngleRotation3D.AngleProperty, value ? LiftAngle : 0, animate);
        Animate(_raise, TranslateTransform3D.OffsetZProperty, value ? LiftZ : 0, animate);
        Animate(SleeveShadow, OpacityProperty, value ? ShadowOpacity : 0, animate);
        Animate(_edgeLight, Brush.OpacityProperty, value ? 1 : 0, animate);
    }

    private static void Animate(IAnimatable target, DependencyProperty property, double to, bool animate)
    {
        if (!animate)
        {
            target.BeginAnimation(property, null);
            ((DependencyObject)target).SetValue(property, to);
            return;
        }
        // No From: a change of mind mid-slide turns back from wherever it is.
        target.BeginAnimation(property, new DoubleAnimation(to, SlideDuration)
        {
            EasingFunction = new PowerEase { Power = 3, EasingMode = EasingMode.EaseInOut },
        });
    }

    // ---- turning ----

    private void StartRendering()
    {
        if (_rendering) return;
        _rendering = true;
        _lastFrame = _clock.Elapsed;
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopRendering()
    {
        if (!_rendering) return;
        _rendering = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var dt = Math.Min(0.05, (now - _lastFrame).TotalSeconds);
        _lastFrame = now;

        _angle = VinylSpin.Advance(_angle, _spin.Speed(now), dt);
        DiscTurn.Angle = _angle;

        if (_slideInPending && !ShouldBeOut && (_spin.StopsAt is not { } stop || now >= stop))
        {
            _slideInPending = false;
            SetOut(false, animate: true);
        }
        // Nothing left to move: no more frames until playback changes (keeps the idle notch at ~0% CPU).
        if (!_spin.IsMoving(now) && !_slideInPending) StopRendering();
    }

    // ---- sleeve ----

    /// <summary>A square card facing the camera; it turns about its left edge so the right edge lifts.</summary>
    private void BuildSleeve()
    {
        var mesh = new MeshGeometry3D
        {
            Positions = { new(-0.5, 0.5, 0), new(0.5, 0.5, 0), new(0.5, -0.5, 0), new(-0.5, -0.5, 0) },
            TextureCoordinates = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) },
            TriangleIndices = { 0, 3, 2, 0, 2, 1 },
        };
        var material = new MaterialGroup { Children = { _coverMaterial, new EmissiveMaterial(_edgeLight) } };
        var transform = new Transform3DGroup
        {
            Children = { new RotateTransform3D(_lift, new Point3D(-0.5, 0, 0)), _raise },
        };
        var card = new GeometryModel3D(mesh, material) { BackMaterial = material, Transform = transform };

        Sleeve.Camera = new PerspectiveCamera(new Point3D(0, 0, CameraDistance), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0),
            2 * Math.Atan(0.5 / CameraDistance) * 180 / Math.PI);
        Sleeve.Children.Add(new ModelVisual3D
        {
            Content = new Model3DGroup { Children = { new AmbientLight(Colors.White), card } },
        });
    }

    /// <summary>The cover with rounded corners, or the note glyph on a tile when the app gives no cover.</summary>
    private void UpdateCover()
    {
        var area = new Rect(0, 0, SleeveSize, SleeveSize);
        var group = new DrawingGroup { ClipGeometry = new RectangleGeometry(area, CornerRadius, CornerRadius) };
        if (_vm.Cover is { } cover && cover.Width > 0 && cover.Height > 0)
        {
            // UniformToFill: cover the square, crop the longer side evenly.
            var scale = Math.Max(SleeveSize / cover.Width, SleeveSize / cover.Height);
            var (w, h) = (cover.Width * scale, cover.Height * scale);
            group.Children.Add(new ImageDrawing(cover, new Rect((SleeveSize - w) / 2, (SleeveSize - h) / 2, w, h)));
        }
        else
        {
            group.Children.Add(new GeometryDrawing((Brush)FindResource("TileBrush"), null, new RectangleGeometry(area)));
            var glyph = new FormattedText("", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface((FontFamily)FindResource("IconFont"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                42, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var origin = new Point((SleeveSize - glyph.Width) / 2, (SleeveSize - glyph.Height) / 2);
            group.Children.Add(new GeometryDrawing((Brush)FindResource("SubTextBrush"), null, glyph.BuildGeometry(origin)));
        }
        _coverMaterial.Brush = new DrawingBrush(group)
        {
            Viewbox = area,
            ViewboxUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.Fill,
        };
    }
}
