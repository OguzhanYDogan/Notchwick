using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Notchwick.Core.Calendar;
using Notchwick.Core.Themes;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public partial class CalendarTab : UserControl
{
    private const double CellHeight = 24, RingSize = 28, NumberHeight = 62;
    private static readonly Duration RingSlide = new(TimeSpan.FromMilliseconds(260));

    private readonly CalendarViewModel _vm;

    public CalendarTab(CalendarViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        ApplyAccent();

        IsVisibleChanged += (_, e) => { if (e.NewValue is true) { ApplyAccent(); vm.Refresh(); } };
        vm.PropertyChanged += OnVmChanged;
        vm.DayEvents.CollectionChanged += (_, _) => UpdateEmpty();
        vm.SelectionMoved += OnSelectionMoved;
        vm.MonthShown += () => PlaceRingAfterLayout();
        vm.Days.CollectionChanged += (_, _) => PlaceRingAfterLayout();
        DaysGrid.SizeChanged += (_, _) => PlaceRing(animate: false);

        // Text boxes: the notch takes keyboard focus only when one is clicked.
        foreach (var box in new[] { TitleBox, StartHourBox, StartMinuteBox, EndHourBox, EndMinuteBox })
        {
            box.PreviewMouseLeftButtonDown += (_, _) => App.Notch?.AllowActivation();
            box.KeyDown += EditorKey;
        }
        // A time box selects its digits when entered, so typing replaces them.
        foreach (var box in new[] { StartHourBox, StartMinuteBox, EndHourBox, EndMinuteBox })
            box.GotKeyboardFocus += (_, _) => box.SelectAll();
        TitleBox.TextChanged += (_, _) => TitleHint.Visibility = TitleBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        ShowNumber(vm.SelectedDate.Day);
        UpdateEditor();
        UpdateEmpty();
    }

    /// <summary>Windows accent colour (re-read each time the tab is shown, in case it was changed).</summary>
    private void ApplyAccent()
    {
        var theme = ThemeService.Current;
        var accent = ThemeService.Visible(AccentColor.Read(ThemeService.ToColor(theme.Accent), theme.IsLight));
        var hex = ThemeService.ToHex(accent);
        // Today's number sits on the accent: dark as long as it reads well there, otherwise white.
        const string dark = "#141414", light = "#FFFFFF";
        var onAccent = Contrast.Ratio(dark, hex) >= 4.5 || Contrast.Ratio(dark, hex) >= Contrast.Ratio(light, hex) ? dark : light;
        Resources["CalOnAccent"] = new SolidColorBrush(ThemeService.ToColor(onAccent));
        Resources["CalTodayDot"] = new SolidColorBrush(ThemeService.ToColor(theme.IsLight ? onAccent : theme.Text));
        Resources["CalAccent"] = new SolidColorBrush(accent);
        Resources["CalAccentSoft"] = new SolidColorBrush(Color.FromArgb(0x38, accent.R, accent.G, accent.B));
        _vm.SetAccent(accent);
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CalendarViewModel.IsEditing)) UpdateEditor();
    }

    private void UpdateEditor()
    {
        var editing = _vm.IsEditing;
        Editor.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        EventsView.Visibility = AddButton.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        UpdateEmpty();
        if (!editing)
        {
            ClosePicker(animate: false);
            // Typing is over: without this the notch stayed pinned open after saving or cancelling.
            if (IsLoaded) App.Notch?.EndActivation();
            return;
        }
        TitleHint.Visibility = TitleBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        // Straight into the title box, like a phone's "new event".
        App.Notch?.AllowActivation();
        Dispatcher.BeginInvoke(() => { TitleBox.Focus(); TitleBox.CaretIndex = TitleBox.Text.Length; }, DispatcherPriority.Input);
    }

    private void UpdateEmpty()
        => NoEvents.Visibility = !_vm.IsEditing && _vm.DayEvents.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void EditorKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _vm.SaveCommand.CanExecute(null) && _vm.CanSave) { _vm.SaveCommand.Execute(null); e.Handled = true; }
        else if (e.Key == Key.Escape) { _vm.CancelCommand.Execute(null); e.Handled = true; }
    }

    private void Day_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: DayCell cell }) _vm.SelectCommand.Execute(cell);
    }

    private void Event_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: EventRow row }) _vm.EditCommand.Execute(row);
    }

    private void OnSelectionMoved(DateOnly from, DateOnly to, bool monthChanged)
    {
        RollNumber(from, to);
        if (monthChanged) PlaceRingAfterLayout(); // new grid: the ring appears in place
        else PlaceRing(animate: true);            // same grid: it slides to the new day
    }


    // ---- colour picker ----

    private const double DotSize = 18, FrameWidth = 190, FrameHeight = 28; // 8 swatches of 22 + padding
    private int _pickerGeneration; // a newer open/close cancels the end of an older one
    private bool _pickerOpen;

    private void ColorDot_Click(object sender, MouseButtonEventArgs e)
    {
        if (_pickerOpen) ClosePicker(animate: true); else OpenPicker();
    }

    private void Swatch_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ColorOption option }) _vm.PickColorCommand.Execute(option);
        ClosePicker(animate: true);
    }

    /// <summary>The frame grows out of the dot like the notch opening, then the colours fade in.</summary>
    private void OpenPicker()
    {
        _pickerOpen = true;
        var gen = ++_pickerGeneration;
        ColorFrame.Visibility = Visibility.Visible;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var d = TimeSpan.FromMilliseconds(250);
        ColorFrame.BeginAnimation(WidthProperty, new DoubleAnimation(DotSize, FrameWidth, d) { EasingFunction = ease });
        ColorFrame.BeginAnimation(HeightProperty, new DoubleAnimation(DotSize, FrameHeight, d) { EasingFunction = ease });
        ColorSwatches.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { BeginTime = TimeSpan.FromMilliseconds(120) });
    }

    /// <summary>The colours fade, then the frame draws back into the dot.</summary>
    private void ClosePicker(bool animate)
    {
        if (!_pickerOpen && ColorFrame.Visibility != Visibility.Visible) return;
        _pickerOpen = false;
        var gen = ++_pickerGeneration;
        if (!animate)
        {
            foreach (var p in new[] { WidthProperty, HeightProperty }) ColorFrame.BeginAnimation(p, null);
            ColorSwatches.BeginAnimation(OpacityProperty, null);
            ColorSwatches.Opacity = 0;
            ColorFrame.Visibility = Visibility.Collapsed;
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var d = TimeSpan.FromMilliseconds(200);
        ColorSwatches.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(80)));
        var shrink = new DoubleAnimation(DotSize, d) { EasingFunction = ease, BeginTime = TimeSpan.FromMilliseconds(40) };
        shrink.Completed += (_, _) => { if (gen == _pickerGeneration) ColorFrame.Visibility = Visibility.Collapsed; };
        ColorFrame.BeginAnimation(WidthProperty, shrink);
        ColorFrame.BeginAnimation(HeightProperty, new DoubleAnimation(DotSize, d) { EasingFunction = ease, BeginTime = TimeSpan.FromMilliseconds(40) });
    }
    // ---- selection ring ----

    private void PlaceRingAfterLayout()
        => Dispatcher.BeginInvoke(() => PlaceRing(animate: false), DispatcherPriority.Loaded);

    private void PlaceRing(bool animate)
    {
        var index = _vm.Days.ToList().FindIndex(d => d.Date == _vm.SelectedDate);
        var cellWidth = DaysGrid.ActualWidth / 7;
        if (index < 0 || cellWidth <= 0) { SelectionRing.Visibility = Visibility.Collapsed; return; }
        SelectionRing.Visibility = Visibility.Visible;
        var left = index % 7 * cellWidth + (cellWidth - RingSize) / 2;
        var top = index / 7 * CellHeight + (CellHeight - RingSize) / 2;
        if (!animate)
        {
            SelectionRing.BeginAnimation(Canvas.LeftProperty, null);
            SelectionRing.BeginAnimation(Canvas.TopProperty, null);
            Canvas.SetLeft(SelectionRing, left);
            Canvas.SetTop(SelectionRing, top);
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        // Animations start from the current (possibly mid-slide) position, so quick clicks stay smooth.
        SelectionRing.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(left, RingSlide) { EasingFunction = ease });
        SelectionRing.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(top, RingSlide) { EasingFunction = ease });
    }

    // ---- big day number ----

    private TextBlock NumberText(int day)
    {
        var number = new TextBlock
        {
            Text = day.ToString(),
            Height = NumberHeight,
            FontSize = 56,
            FontWeight = FontWeights.Light,
        };
        number.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        return number;
    }

    private void ShowNumber(int day)
    {
        NumberStrip.BeginAnimation(MarginProperty, null);
        NumberStrip.Children.Clear();
        NumberStrip.Children.Add(NumberText(day));
        NumberStrip.Margin = new Thickness(0);
    }

    /// <summary>Scrolls the number through the days in between, upwards going forward and downwards going back.</summary>
    private void RollNumber(DateOnly from, DateOnly to)
    {
        var steps = DayRoll.Steps(from, to);
        if (steps.Count < 2) { ShowNumber(to.Day); return; }

        var forward = to > from;
        var strip = forward ? steps : steps.Reverse().ToList(); // top to bottom
        NumberStrip.BeginAnimation(MarginProperty, null);
        NumberStrip.Children.Clear();
        foreach (var n in strip) NumberStrip.Children.Add(NumberText(n));

        var travel = (steps.Count - 1) * NumberHeight;
        var start = new Thickness(0, forward ? 0 : -travel, 0, 0);
        var end = new Thickness(0, forward ? -travel : 0, 0, 0);
        NumberStrip.Margin = start;
        var ms = Math.Min(160 + 45 * (steps.Count - 1), 420);
        var roll = new ThicknessAnimation(start, end, TimeSpan.FromMilliseconds(ms))
        { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        roll.Completed += (_, _) => { if (_vm.SelectedDate == to) ShowNumber(to.Day); };
        NumberStrip.BeginAnimation(MarginProperty, roll);
    }
}
