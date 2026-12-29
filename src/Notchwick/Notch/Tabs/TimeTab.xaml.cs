using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Notchwick.Controls;
using Notchwick.Core.Clocks;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

/// <summary>Timer, pomodoro, stopwatch and alarms: one glass ring on the left, what belongs to the mode beside it.</summary>
public partial class TimeTab : UserControl
{
    private const double BeadRadius = 13, SecondBeadRadius = 6;

    private readonly TimeViewModel _vm;
    // While on screen. The stopwatch shows tenths; for the others the seconds are enough.
    private readonly DispatcherTimer _tick = new(DispatcherPriority.Render);
    private TimePanel? _panel;

    public TimeTab(TimeViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;

        DialHost.Place = PlaceBead;
        Ring.Moved += DialHost.Move;
        PlainBead.Visibility = DialHost.HasLenses ? Visibility.Collapsed : Visibility.Visible;
        ModeLens.Place = PlaceMode;
        ModeLens.Drawn += () => ModePlain.Margin = new Thickness(ModeLens.Pill.Center.X - ModePlain.Width / 2, 0, 0, 0);
        ModePlain.Visibility = ModeLens.HasLenses ? Visibility.Collapsed : Visibility.Visible;

        DialHost.MouseLeftButtonDown += DialDown;
        DialHost.MouseMove += DialMove;
        DialHost.MouseLeftButtonUp += (_, _) => DialHost.ReleaseMouseCapture();
        DialHost.LostMouseCapture += (_, _) => { vm.Dial.Release(); vm.KeepTime(); ShowClock(); };
        DialHost.MouseWheel += (_, e) => { if (vm.CanTurn) { vm.Nudge(Math.Sign(e.Delta), IsOnSeconds(e)); _keep.Stop(); _keep.Start(); e.Handled = true; } };
        DialHost.KeyDown += DialKey;
        _keep.Tick += (_, _) => { _keep.Stop(); vm.KeepTime(); };

        // Text boxes: the notch takes keyboard focus only when one is clicked.
        foreach (var box in new[] { NameBox, TimeBox, AlarmNameBox })
        {
            box.PreviewMouseLeftButtonDown += (_, _) => App.Notch?.AllowActivation();
            box.LostKeyboardFocus += (_, e) => { if (e.NewFocus is not TextBox) App.Notch?.EndActivation(); };
            box.TextChanged += (_, _) => ShowHints();
            box.KeyDown += BoxKey;
        }
        TimeBox.GotKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(TimeBox.SelectAll);

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimeViewModel.Panel)) ShowPanel();
            if (e.PropertyName == nameof(TimeViewModel.Mode)) ShowMode();
            if (e.PropertyName is nameof(TimeViewModel.IsRunning) or nameof(TimeViewModel.EditIsReminder) or nameof(TimeViewModel.IsTimeWrong)) ShowButtons();
            if (e.PropertyName == nameof(TimeViewModel.Laps)) NoLaps.Visibility = vm.Laps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        };
        vm.Shown += ShowClock;
        _tick.Tick += (_, _) => vm.Tick();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) vm.Refresh();
            SetPace();
        };
        ShowMode();
        ShowPanel();
        ShowButtons();
        ShowHints();
        ShowClock();
    }

    private readonly DispatcherTimer _keep = new() { Interval = TimeSpan.FromSeconds(1) };

    private void SetPace()
    {
        _tick.Interval = TimeSpan.FromMilliseconds(_vm.Mode == TimeMode.Watch && _vm.IsRunning ? 50 : 250);
        if (IsVisible) _tick.Start(); else _tick.Stop();
    }

    private void ShowMode()
    {
        foreach (Button b in ModeButtons.Children) b.Tag = b.CommandParameter is TimeMode m && m == _vm.Mode;
        ModeLens.Move();
        SetPace();
    }

    private void PlaceMode()
    {
        var width = ModeLens.ActualWidth / 4;
        var pill = ModeLens.Pill;
        (pill.HalfWidth, pill.HalfHeight, pill.Visible) = (width / 2 - 1.5, ModeLens.ActualHeight / 2 - 3, true);
        pill.MoveTo(((int)_vm.Mode + 0.5) * width, ModeLens.ActualHeight / 2);
    }

    private void PlaceBead()
    {
        var (at, scale) = Ring.Bead;
        var bead = DialHost.Bead;
        (bead.HalfWidth, bead.HalfHeight, bead.Visible) = (BeadRadius * scale, BeadRadius * scale, true);
        bead.Put(at.X, at.Y);
        var (secondAt, shown) = Ring.SecondBead;
        var small = DialHost.Pill;
        (small.HalfWidth, small.HalfHeight, small.Visible) = (SecondBeadRadius * shown, SecondBeadRadius * shown, shown > 0.05);
        small.Put(secondAt.X, secondAt.Y);
        if (PlainBead.Visibility != Visibility.Visible) return;
        PlainBead.Width = PlainBead.Height = 2 * BeadRadius * scale;
        PlainBead.Margin = new Thickness(at.X - BeadRadius * scale, at.Y - BeadRadius * scale, 0, 0);
    }

    private void ShowClock()
    {
        var (text, value) = _vm.Big;
        // Smaller while the ring of seconds is around it
        Big.FontSize = (text.Length > 6, _vm.CanTurn) switch { (true, true) => 23, (true, false) => 28, (false, true) => 32, _ => 37 };
        Big.Show(text, value);
        Ring.Show(_vm.Look(), _vm.Dial.IsHeld);
        var p = _vm.Pomodoro;
        FocusNumber.Show($"{p.Focus}", p.Focus);
        ShortNumber.Show($"{p.ShortBreak}", p.ShortBreak);
        LongNumber.Show($"{p.LongBreak}", p.LongBreak);
    }

    private void ShowPanel()
    {
        if (_panel == _vm.Panel) return;
        var typing = _panel == TimePanel.AlarmEdit;
        _panel = _vm.Panel;
        foreach (FrameworkElement panel in Panels.Children)
        {
            var on = panel.Name == _panel.ToString();
            panel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            panel.BeginAnimation(OpacityProperty, on && IsVisible && SystemParameters.ClientAreaAnimation
                ? new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) : null);
        }
        if (_panel == TimePanel.AlarmEdit)
        {
            // Straight into the time, like the calendar's editor
            App.Notch?.AllowActivation();
            Dispatcher.BeginInvoke(() => TimeBox.Focus(), DispatcherPriority.Input);
        }
        else if (typing) App.Notch?.EndActivation();
    }

    private void ShowButtons()
    {
        var idle = _vm.IsRunning ? Visibility.Collapsed : Visibility.Visible;
        TimerGo.Visibility = PomodoroGo.Visibility = WatchGo.Visibility = WatchReset.Visibility = idle;
        (KindAlarm.Tag, KindReminder.Tag) = (!_vm.EditIsReminder, _vm.EditIsReminder);
        TimeTile.SetResourceReference(Border.BorderBrushProperty, _vm.IsTimeWrong ? "DangerBrush" : "GlassEdgeBrush");
        if (_vm.IsTimeWrong) { TimeBox.Focus(); TimeBox.SelectAll(); }
        SetPace();
    }

    private void ShowHints()
    {
        NameHint.Visibility = NameBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        AlarmNameHint.Visibility = AlarmNameBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BoxKey(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Escape)) return;
        e.Handled = true;
        if (sender == NameBox)
        {
            if (e.Key == Key.Enter) _vm.StartTimerCommand.Execute(null);
            Keyboard.ClearFocus();
        }
        else if (e.Key == Key.Enter) _vm.SaveAlarmCommand.Execute(null);
        else _vm.CancelEditCommand.Execute(null);
    }

    // ---- turning the ring ----

    private (double X, double Y) FromMiddle(MouseEventArgs e)
    {
        var p = e.GetPosition(DialHost);
        return (p.X - ClockDial.Size / 2, p.Y - ClockDial.Size / 2);
    }

    /// <summary>Over the inner ring the wheel turns the seconds.</summary>
    private bool IsOnSeconds(MouseEventArgs e)
    {
        var (x, y) = FromMiddle(e);
        return _vm.Dial.PartAt(x, y) == TimerDial.Part.Seconds;
    }

    private void DialDown(object sender, MouseButtonEventArgs e)
    {
        var (x, y) = FromMiddle(e);
        if (!_vm.CanTurn || !_vm.Dial.Press(x, y)) return;
        DialHost.CaptureMouse();
        _vm.Turned();
    }

    private void DialMove(object sender, MouseEventArgs e)
    {
        var (x, y) = FromMiddle(e);
        DialHost.Cursor = _vm.Dial.IsHeld ? Cursors.SizeAll : _vm.CanTurn && _vm.Dial.PartAt(x, y) != TimerDial.Part.None ? Cursors.Hand : null;
        if (!_vm.Dial.IsHeld) return;
        _vm.Dial.Drag(x, y);
        _vm.Turned();
    }

    private void DialKey(object sender, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Up or Key.Right => 1, Key.Down or Key.Left => -1, Key.PageUp => 10, Key.PageDown => -10, _ => 0 };
        if (step == 0 || !_vm.CanTurn) return;
        e.Handled = true;
        _vm.Nudge(step, Keyboard.Modifiers == ModifierKeys.Shift);
        _keep.Stop();
        _keep.Start();
    }
}
