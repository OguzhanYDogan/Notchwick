using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Notchwick.Core.Audio;

namespace Notchwick.Controls;

/// <summary>
/// One side of the audio tab: level, mute and devices. A glass bead sits on the volume line and a glass pill on the
/// chosen device; both bend what is under them (see LensHost).
/// </summary>
public partial class DeviceColumn : UserControl
{
    private const double RowHalf = 17, Side = 6, BeadInset = 14;
    private const double BeadWidth = 16, BeadHeight = 11;

    private double _rowPitch = 36;

    public static readonly DependencyProperty HeaderProperty = Register(nameof(Header), typeof(string), "");
    public static readonly DependencyProperty GlyphProperty = Register(nameof(Glyph), typeof(string), "");
    public static readonly DependencyProperty HasDeviceProperty = Register(nameof(HasDevice), typeof(bool), false);
    public static readonly DependencyProperty IsMutedProperty = Register(nameof(IsMuted), typeof(bool), false);
    public static readonly DependencyProperty MuteCommandProperty = Register(nameof(MuteCommand), typeof(ICommand), null);
    public static readonly DependencyProperty MuteTipProperty = Register(nameof(MuteTip), typeof(string), "");
    public static readonly DependencyProperty SelectCommandProperty = Register(nameof(SelectCommand), typeof(ICommand), null);
    public static readonly DependencyProperty DevicesProperty = DependencyProperty.Register(nameof(Devices), typeof(IEnumerable),
        typeof(DeviceColumn), new PropertyMetadata(null, (d, e) => ((DeviceColumn)d).OnDevices(e)));
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double),
        typeof(DeviceColumn), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnState));

    public string Header { get => (string)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public bool HasDevice { get => (bool)GetValue(HasDeviceProperty); set => SetValue(HasDeviceProperty, value); }
    public bool IsMuted { get => (bool)GetValue(IsMutedProperty); set => SetValue(IsMutedProperty, value); }
    public ICommand? MuteCommand { get => (ICommand?)GetValue(MuteCommandProperty); set => SetValue(MuteCommandProperty, value); }
    public string MuteTip { get => (string)GetValue(MuteTipProperty); set => SetValue(MuteTipProperty, value); }
    public ICommand? SelectCommand { get => (ICommand?)GetValue(SelectCommandProperty); set => SetValue(SelectCommandProperty, value); }
    public IEnumerable? Devices { get => (IEnumerable?)GetValue(DevicesProperty); set => SetValue(DevicesProperty, value); }
    /// <summary>The volume, 0–100.</summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public DeviceColumn()
    {
        InitializeComponent();
        Body.DataContext = this; // not the control's own: the audio tab's bindings on it still need the view model
        SmoothSlider.Attach(Volume, cornerRadius: 0, inset: BeadInset);
        if (!Glass.HasLenses) PlainBead.Visibility = PlainRow.Visibility = Visibility.Visible;
        Glass.Place = Place;
        Glass.Drawn += Follow;

        Volume.GotMouseCapture += (_, _) => Press(true);
        Volume.LostMouseCapture += (_, _) => Press(false);
        List.ScrollChanged += (_, _) => Glass.Move();
        Rows.SizeChanged += (_, _) => Glass.Move();
        ShowState();
    }

    private void Press(bool pressed)
    {
        Glass.Bead.SetPressed(pressed);
        Glass.Move();
    }

    private static DependencyProperty Register(string name, Type type, object? value) =>
        DependencyProperty.Register(name, type, typeof(DeviceColumn), new PropertyMetadata(value, OnState));

    private static void OnState(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DeviceColumn)d;
        column.ShowState();
        column.Glass.Move();
    }

    private void OnDevices(DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= OnDevicesChanged;
        if (e.NewValue is INotifyCollectionChanged now) now.CollectionChanged += OnDevicesChanged;
        Glass.Move();
    }

    private void OnDevicesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Glass.Move();

    private void ShowState()
    {
        Level.Text = !HasDevice ? "" : IsMuted ? "Sessiz" : $"%{Value:0}";
        // A muted toggle turns red so the state is obvious at a glance.
        Mute.SetResourceReference(ForegroundProperty, IsMuted ? "DangerBrush" : "TextBrush");
        Mute.IsEnabled = HasDevice;
        Mute.ToolTip = MuteTip;
        Fill.Opacity = IsMuted ? 0.4 : 1;
        Line.Opacity = HasDevice ? 1 : 0.35;
    }

    private int ChosenRow()
    {
        var i = 0;
        foreach (var device in Devices ?? Array.Empty<AudioDevice>())
        {
            if (device is AudioDevice { IsDefault: true }) return i;
            i++;
        }
        return -1;
    }

    private void Place()
    {
        var top = List.TranslatePoint(new Point(), Glass).Y;
        Glass.PillTop = top;

        var bead = Glass.Bead;
        (bead.HalfWidth, bead.HalfHeight, bead.Visible) = (BeadWidth, BeadHeight, HasDevice);
        bead.MoveTo(Side + BeadInset + (Glass.ActualWidth - 2 * (Side + BeadInset)) * Value / 100, top / 2);

        // Rows are rounded to whole screen pixels, so their height is measured; a refilled list has no size yet.
        if (Rows.ItemContainerGenerator.ContainerFromIndex(0) is FrameworkElement { ActualHeight: > 0 } first) _rowPitch = first.ActualHeight;
        // The list is refilled when the choice changes: while it is empty the pill stays where it is.
        var row = ChosenRow();
        var pill = Glass.Pill;
        (pill.HalfWidth, pill.HalfHeight, pill.Visible, pill.Shift) = (List.ViewportWidth / 2, RowHalf, row >= 0, -List.VerticalOffset);
        if (row >= 0) pill.MoveTo(Side + List.ViewportWidth / 2, top + row * _rowPitch + RowHalf);
    }

    /// <summary>What moves along with the lenses: the line's fill, and the stand-ins where there are no lenses.</summary>
    private void Follow()
    {
        Fill.Width = Math.Max(Line.Height, Glass.Bead.Center.X - Side);
        if (Glass.HasLenses) return;
        PlainBead.Margin = new Thickness(Glass.Bead.Center.X - PlainBead.Width / 2, 0, 0, 0);
        PlainBead.Opacity = Glass.Bead.Visible ? 1 : 0;
        PlainRow.Margin = new Thickness(0, Math.Max(0, Glass.Pill.Center.Y - Glass.PillTop - RowHalf), 0, 0);
        PlainRow.Opacity = Glass.Pill.Visible ? 1 : 0;
    }
}
