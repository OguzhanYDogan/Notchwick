using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Core.Calendar;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public sealed record DayCell(DateOnly Date, bool IsToday, bool InMonth, bool IsWeekend, bool HasEvents)
{
    public int Number => Date.Day;
}

/// <summary>An event in the list, with its colour (strip, time) and a soft tint of it (background).</summary>
public sealed record EventRow(CalendarEvent Event, string Time, bool IsPast, Brush Color, Brush Soft)
{
    /// <summary>"15 dk"; null without a reminder.</summary>
    public string? Remind => EventReminder.Label(Event.Remind);
}

/// <summary>One swatch in the colour picker.</summary>
public sealed record ColorOption(string Key, Brush Brush);

/// <summary>One choice in the reminder strip.</summary>
public sealed record RemindOption(int? Minutes, string Text, string Tip, bool IsChosen);

/// <summary>Calendar tab: a month view on the right, the selected day's events and their editor on the left.</summary>
public partial class CalendarViewModel : ObservableObject
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly EventService _events;
    private int _year, _month;
    private DateOnly _today;
    private Guid? _editingId;

    public ObservableCollection<DayCell> Days { get; } = [];
    public ObservableCollection<EventRow> DayEvents { get; } = [];

    [ObservableProperty] private DateOnly _selectedDate;
    [ObservableProperty] private string _monthTitle = "";
    [ObservableProperty] private string _dayName = "";

    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _editTitle = "";
    [ObservableProperty] private string _startHour = "";
    [ObservableProperty] private string _startMinute = "";
    [ObservableProperty] private string _endHour = "";
    [ObservableProperty] private string _endMinute = "";
    [ObservableProperty] private bool _canSave;
    [ObservableProperty] private string _editColor = EventColors.Accent;
    [ObservableProperty] private Brush _editColorBrush = Brushes.Transparent;

    [ObservableProperty] private int? _editRemind;
    [ObservableProperty] private string _editRemindText = "";
    [ObservableProperty] private IReadOnlyList<RemindOption> _remindOptions = [];

    public ObservableCollection<ColorOption> ColorOptions { get; } = [];
    private Color _accent = Color.FromRgb(0x2B, 0x6C, 0xDF);

    /// <summary>The selection moved (from, to); monthChanged is true when the month grid was rebuilt for it.</summary>
    public event Action<DateOnly, DateOnly, bool>? SelectionMoved;

    /// <summary>The grid shows another month (arrows), the selection stays where it was.</summary>
    public event Action? MonthShown;

    public CalendarViewModel(EventService events)
    {
        _events = events;
        _today = DateOnly.FromDateTime(DateTime.Now);
        _selectedDate = _today;
        ShowMonth(_today.Year, _today.Month);
        UpdateDay();
    }

    /// <summary>Called when the tab comes into view: picks up a new day after midnight and refreshes "past" events.</summary>
    public void Refresh()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (today != _today) { _today = today; ShowMonth(_year, _month); }
        UpdateDay();
    }

    [RelayCommand]
    private void Select(DayCell cell) => SelectDate(cell.Date);

    [RelayCommand]
    private void Today() => SelectDate(_today);

    [RelayCommand] private void PreviousMonth() => ShiftMonth(-1);
    [RelayCommand] private void NextMonth() => ShiftMonth(1);

    private void ShiftMonth(int by)
    {
        var first = new DateOnly(_year, _month, 1).AddMonths(by);
        ShowMonth(first.Year, first.Month);
        MonthShown?.Invoke();
    }

    private void SelectDate(DateOnly date)
    {
        var from = SelectedDate;
        var monthChanged = date.Year != _year || date.Month != _month;
        if (monthChanged) ShowMonth(date.Year, date.Month);
        if (IsEditing) Cancel();
        SelectedDate = date;
        UpdateDay();
        SelectionMoved?.Invoke(from, date, monthChanged);
    }

    private void ShowMonth(int year, int month)
    {
        (_year, _month) = (year, month);
        MonthTitle = new DateTime(year, month, 1).ToString("MMMM yyyy", Turkish);
        var busy = _events.All.Select(e => e.Date).ToHashSet();
        Days.Clear();
        foreach (var d in MonthGrid.Days(year, month))
            Days.Add(new DayCell(d, d == _today, d.Month == month,
                d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday, busy.Contains(d)));
    }

    private void UpdateDay()
    {
        DayName = SelectedDate.ToString("dddd", Turkish).ToUpper(Turkish);
        var now = DateTime.Now;
        DayEvents.Clear();
        foreach (var e in CalendarEvents.ForDay(_events.All, SelectedDate))
            DayEvents.Add(new EventRow(e, $"{TimeInput.Format(e.Start)} – {TimeInput.Format(e.End)}",
                SelectedDate.ToDateTime(e.End) <= now, BrushFor(e.Color), BrushFor(e.Color, 0x38)));
    }

    // ---- colours ----

    /// <summary>The Windows accent, read by the view: the default event colour and the first swatch.</summary>
    public void SetAccent(Color accent)
    {
        _accent = accent;
        ColorOptions.Clear();
        foreach (var (key, _) in EventColors.Palette) ColorOptions.Add(new ColorOption(key, BrushFor(key)));
        EditColorBrush = BrushFor(EditColor);
        UpdateDay();
    }

    [RelayCommand]
    private void PickColor(ColorOption option) => EditColor = option.Key;

    partial void OnEditColorChanged(string value) => EditColorBrush = BrushFor(value);

    private Brush BrushFor(string? key, byte alpha = 0xFF)
    {
        var c = EventColors.Hex(key) is { } hex ? ThemeService.Visible(ThemeService.ToColor(hex)) : _accent;
        var brush = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        brush.Freeze();
        return brush;
    }

    // ---- editor ----

    [RelayCommand]
    private void Add()
    {
        _editingId = null;
        var (start, end) = EventRules.DefaultSlot(DateTime.Now, SelectedDate);
        EditTitle = "";
        EditColor = EventColors.Accent;
        SetRemind(EventReminder.Default);
        SetTimes(start, end);
        IsEditing = true;
    }

    [RelayCommand]
    private void Edit(EventRow row)
    {
        _editingId = row.Event.Id;
        EditTitle = row.Event.Title;
        EditColor = row.Event.Color ?? EventColors.Accent;
        SetRemind(row.Event.Remind);
        SetTimes(row.Event.Start, row.Event.End);
        IsEditing = true;
    }

    [RelayCommand]
    private void Cancel() => IsEditing = false;

    [RelayCommand]
    private void Save()
    {
        if (!TryReadEditor(out var start, out var end)) return;
        var color = EditColor == EventColors.Accent ? null : EditColor;
        _events.Put(new CalendarEvent(_editingId ?? Guid.NewGuid(), SelectedDate, start, end, EditTitle.Trim(), color, EditRemind));
        IsEditing = false;
        ShowChanged();
    }

    [RelayCommand]
    private void Delete(EventRow row)
    {
        _events.Remove(row.Event.Id);
        ShowChanged();
    }

    [RelayCommand]
    private void PickRemind(RemindOption option) => SetRemind(option.Minutes);

    private void SetRemind(int? minutes)
    {
        EditRemind = minutes;
        EditRemindText = EventReminder.Long(minutes);
        RemindOptions = EventReminder.Choices.Select(c => new RemindOption(c.Minutes, c.Short, c.Minutes == null ? "Hatırlatma yok" : c.Long, c.Minutes == minutes)).ToList();
    }

    /// <summary>
    /// The arrows above and below the time boxes. The parameter names the box and the way:
    /// "StartHour+", "EndMinute-" and so on. A box holding something that is not a number is left alone.
    /// </summary>
    [RelayCommand]
    private void Step(string which)
    {
        var dir = which.EndsWith('+') ? 1 : -1;
        switch (which.TrimEnd('+', '-'))
        {
            case "StartHour": StartHour = StepHour(StartHour, dir); break;
            case "StartMinute": StartMinute = StepMinute(StartMinute, dir); break;
            case "EndHour": EndHour = StepHour(EndHour, dir); break;
            case "EndMinute": EndMinute = StepMinute(EndMinute, dir); break;
        }
    }

    private static string StepHour(string text, int dir)
        => TimeInput.TryParseHour(text, out var h) ? TimeInput.TwoDigits(TimeInput.StepHour(h, dir)) : text;

    private static string StepMinute(string text, int dir)
        => TimeInput.TryParseMinute(text, out var m) ? TimeInput.TwoDigits(TimeInput.StepMinute(m, dir)) : text;

    private void SetTimes(TimeOnly start, TimeOnly end)
    {
        StartHour = TimeInput.TwoDigits(start.Hour);
        StartMinute = TimeInput.TwoDigits(start.Minute);
        EndHour = TimeInput.TwoDigits(end.Hour);
        EndMinute = TimeInput.TwoDigits(end.Minute);
    }

    partial void OnEditTitleChanged(string value) => UpdateCanSave();
    partial void OnStartHourChanged(string value) => UpdateCanSave();
    partial void OnStartMinuteChanged(string value) => UpdateCanSave();
    partial void OnEndHourChanged(string value) => UpdateCanSave();
    partial void OnEndMinuteChanged(string value) => UpdateCanSave();

    private void UpdateCanSave() => CanSave = TryReadEditor(out _, out _);

    private bool TryReadEditor(out TimeOnly start, out TimeOnly end)
    {
        start = end = default;
        if (!TimeInput.TryParseHour(StartHour, out var sh) || !TimeInput.TryParseMinute(StartMinute, out var sm) ||
            !TimeInput.TryParseHour(EndHour, out var eh) || !TimeInput.TryParseMinute(EndMinute, out var em)) return false;
        (start, end) = (new TimeOnly(sh, sm), new TimeOnly(eh, em));
        return EventRules.CanSave(EditTitle, start, end);
    }

    private void ShowChanged()
    {
        ShowMonth(_year, _month); // event dots
        UpdateDay();
    }
}
