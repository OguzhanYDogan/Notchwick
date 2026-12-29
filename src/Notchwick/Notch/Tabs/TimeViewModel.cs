using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Controls;
using Notchwick.Core.Clocks;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public enum TimeMode { Timer, Pomodoro, Watch, Alarms }

/// <summary>What stands beside the ring.</summary>
public enum TimePanel { TimerSet, TimerOn, PomodoroSet, PomodoroOn, Watch, Alarms, AlarmEdit }

/// <summary>The time tab: timer, pomodoro, stopwatch and alarms around one ring. The clocks themselves are in ClockService.</summary>
public partial class TimeViewModel : ObservableObject
{
    private readonly ClockService _clocks;
    private ClockState State => _clocks.State;
    private static DateTime Now => DateTime.UtcNow;

    public TimerDial Dial { get; } = new();

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Panel))] private TimeMode _mode;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _hint = "";
    [ObservableProperty] private string _sub = "";
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isWatchOn;
    [ObservableProperty] private string _goLabel = "";

    /// <summary>The number in the middle of the ring, and the value behind it.</summary>
    public (string Text, double Value) Big { get; private set; } = ("", 0);

    /// <summary>The ring, the number or the texts are to be shown anew.</summary>
    public event Action? Shown;

    public sealed record Preset(int Minutes, string Text, bool IsChosen);
    public sealed record LapRow(string Name, string Time);

    [ObservableProperty] private IReadOnlyList<Preset> _presets = [];
    [ObservableProperty] private IReadOnlyList<LapRow> _laps = [];
    public ObservableCollection<AlarmRowModel> Alarms { get; } = [];

    public Pomodoro Pomodoro => State.Pomodoro;

    public TimeViewModel(ClockService clocks)
    {
        _clocks = clocks;
        Dial.Set(State.Minutes, State.Seconds);
        foreach (var name in AlarmText.DayNames) EditDays.Add(new DayOption(name));
        // Straight to what is going on
        _mode = State.Timer.IsOn ? TimeMode.Timer : State.Pomodoro.IsOn ? TimeMode.Pomodoro : State.Watch.IsOn ? TimeMode.Watch : TimeMode.Timer;
        clocks.Changed += () => { FillAlarms(); Refresh(); };
        FillAlarms();
        Refresh();
    }

    public TimePanel Panel => Mode switch
    {
        TimeMode.Timer => State.Timer.IsOn ? TimePanel.TimerOn : TimePanel.TimerSet,
        TimeMode.Pomodoro => State.Pomodoro.IsOn ? TimePanel.PomodoroOn : TimePanel.PomodoroSet,
        TimeMode.Watch => TimePanel.Watch,
        _ => IsEditing ? TimePanel.AlarmEdit : TimePanel.Alarms,
    };

    /// <summary>The ring can be turned.</summary>
    public bool CanTurn => Panel == TimePanel.TimerSet;

    partial void OnModeChanged(TimeMode value) { IsEditing = false; Refresh(); }

    [RelayCommand] private void Choose(TimeMode mode) => Mode = mode;

    /// <summary>All texts from the state of the clocks.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Panel));
        var chosen = Dial.Seconds == 0 ? Dial.Minutes : 0;
        if (Presets.Count == 0 || Presets.Any(p => p.IsChosen != (p.Minutes == chosen)))
            Presets = new[] { 5, 10, 15, 30, 45, 60 }.Select(m => new Preset(m, $"{m} dk", m == chosen)).ToList();
        if (Laps.Count != State.Watch.Laps.Count)
            Laps = State.Watch.Laps.Select((l, i) => new LapRow($"Tur {State.Watch.Laps.Count - i}", ClockText.Tenths(l))).ToList();
        IsWatchOn = State.Watch.IsOn;
        Tick();
    }

    /// <summary>Only what moves by itself.</summary>
    public void Tick()
    {
        var now = Now;
        switch (Mode)
        {
            case TimeMode.Timer:
                var t = State.Timer;
                IsRunning = t.IsRunning;
                var left = t.IsOn ? t.Left(now) : Dial.Time;
                Big = (ClockText.Left(left), left.TotalSeconds);
                Title = t.Name.Length > 0 ? t.Name : "Zamanlayıcı";
                Hint = t.IsRunning ? $"Saat {At(left)} olunca çalacak" : "Duraklatıldı";
                Sub = !t.IsOn ? "çevirerek ayarla" : t.IsRunning ? "kaldı" : "duraklatıldı";
                GoLabel = "Sürdür";
                break;
            case TimeMode.Pomodoro:
                var p = State.Pomodoro;
                IsRunning = p.Clock.IsRunning;
                var rest = p.IsOn ? p.Clock.Left(now) : TimeSpan.FromMinutes(p.Focus);
                Big = (ClockText.Left(rest), rest.TotalSeconds);
                Title = Pomodoro.NameOf(p.Step);
                Hint = !p.Clock.IsRunning ? p.IsWaiting ? "Hazır olunca başlat" : "Duraklatıldı"
                    : p.Step == Pomodoro.StepCount - 1 ? $"Tur {At(rest)} olunca biter"
                    : $"{At(rest)} olunca {(p.IsBreak ? "odak" : p.Step == Pomodoro.StepCount - 2 ? "uzun mola" : "mola")}";
                Sub = !p.IsOn ? "4 odak, 4 mola" : p.IsBreak ? "mola" : $"Odak {p.Step / 2 + 1} / 4";
                GoLabel = p.IsWaiting ? "Başla" : "Sürdür";
                break;
            case TimeMode.Watch:
                var w = State.Watch;
                IsRunning = w.IsRunning;
                var passed = w.Elapsed(now);
                Big = (ClockText.Tenths(passed), passed.TotalSeconds);
                Sub = w.IsRunning ? "" : w.IsOn ? "durduruldu" : "hazır";
                GoLabel = w.IsOn ? "Sürdür" : "Başlat";
                break;
            default:
                var local = DateTime.Now;
                IsRunning = false;
                Big = (local.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture), local.TimeOfDay.TotalMinutes);
                Sub = State.NextAlarm()?.Due is { } due ? AlarmText.In(due - local) : "alarm yok";
                break;
        }
        Shown?.Invoke();
    }

    private static string At(TimeSpan left) => DateTime.Now.Add(left).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    private IReadOnlyList<(double, double)>? _segments;

    public DialLook Look()
    {
        var now = Now;
        if (Mode != TimeMode.Pomodoro) _segments = null;
        switch (Mode)
        {
            case TimeMode.Timer when !State.Timer.IsOn: return new(Dial.Place, Bead: Dial.IsHeld ? 1.12 : 1, Seconds: Dial.SecondPlace);
            case TimeMode.Timer: return new(State.Timer.Share(now), Dimmed: !State.Timer.IsRunning);
            case TimeMode.Pomodoro:
                var p = State.Pomodoro;
                var segments = p.Segments();
                if (_segments == null || !_segments.SequenceEqual(segments)) _segments = segments;
                return new(p.Progress(now), Dimmed: p.IsOn && !p.Clock.IsRunning, Segments: _segments);
            case TimeMode.Watch: return new(State.Watch.Elapsed(now).TotalSeconds % 60 / 60, Dimmed: State.Watch.IsOn && !State.Watch.IsRunning);
            default:
                var local = DateTime.Now;
                var wait = State.NextAlarm()?.Due is { } due ? Math.Clamp((due - local).TotalHours / 12, 0, 0.9999) : 0;
                return new(wait, local.TimeOfDay.TotalHours / 12 % 1, 0.72, false, null,
                    State.Alarms.Where(a => a.IsOn).Select(a => (a.Hour % 12 + a.Minute / 60.0) / 12).ToList());
        }
    }

    // ---- timer ----

    /// <summary>The ring was turned.</summary>
    public void Turned() => Refresh();

    /// <summary>The ring was let go: keep the length for next time.</summary>
    public void KeepTime()
    {
        if (State.Minutes == Dial.Minutes && State.Seconds == Dial.Seconds) return;
        (State.Minutes, State.Seconds) = (Dial.Minutes, Dial.Seconds);
        _clocks.Update();
    }

    public void Nudge(int steps, bool seconds)
    {
        if (seconds) Dial.SetSeconds(Dial.Seconds + steps * TimerDial.SecondStep);
        else Dial.SetMinutes(Dial.Minutes + steps);
        Refresh();
    }

    [RelayCommand] private void Pick(int minutes) { Dial.Set(minutes, 0); Refresh(); KeepTime(); }

    [RelayCommand]
    private void StartTimer()
    {
        (State.Minutes, State.Seconds) = (Dial.Minutes, Dial.Seconds);
        State.Timer.Start(Now, Dial.Time, Name.Trim());
        Name = "";
        _clocks.Update();
    }

    [RelayCommand] private void AddMinutes(int minutes) { State.Timer.Add(Now, TimeSpan.FromMinutes(minutes)); _clocks.Update(); }
    [RelayCommand] private void ToggleTimer() { State.Timer.Toggle(Now); _clocks.Update(); }
    [RelayCommand] private void EndTimer() { State.Timer.Stop(); State.Timer.Name = ""; _clocks.Update(); }

    // ---- pomodoro ----

    /// <summary>"f+", "s-", ...: which length, and up or down.</summary>
    [RelayCommand]
    private void Step(string what)
    {
        var dir = what[1] == '+' ? 1 : -1;
        if (what[0] == 'f') Pomodoro.ChangeFocus(dir);
        else if (what[0] == 's') Pomodoro.ChangeShortBreak(dir);
        else Pomodoro.ChangeLongBreak(dir);
        _clocks.Update();
    }

    [RelayCommand] private void StartPomodoro() { Pomodoro.Start(Now); _clocks.Update(); }
    [RelayCommand] private void TogglePomodoro() { Pomodoro.Clock.Toggle(Now); _clocks.Update(); }
    [RelayCommand] private void SkipStep() { Pomodoro.Skip(Now); _clocks.Update(); }
    [RelayCommand] private void EndPomodoro() { Pomodoro.Stop(); _clocks.Update(); }

    // ---- stopwatch ----

    [RelayCommand] private void ToggleWatch() { State.Watch.Toggle(Now); _clocks.Update(); }
    [RelayCommand] private void Lap() { State.Watch.Lap(Now); _clocks.Update(); }
    [RelayCommand] private void ResetWatch() { State.Watch.Reset(); _clocks.Update(); }

    // ---- alarms ----

    /// <summary>The rows stay the same objects while they can: their switches are in the middle of a movement.</summary>
    private void FillAlarms()
    {
        if (!Alarms.Select(r => r.Alarm).SequenceEqual(State.Alarms))
        {
            Alarms.Clear();
            foreach (var a in State.Alarms) Alarms.Add(new AlarmRowModel(a, this));
        }
        foreach (var r in Alarms) r.Refresh();
        OnPropertyChanged(nameof(HasNoAlarms));
    }

    public bool HasNoAlarms => Alarms.Count == 0;

    internal void Switch(Alarm alarm, bool on) { alarm.Switch(on, DateTime.Now); _clocks.Update(); }

    public void Delete(AlarmRowModel row) { State.Alarms.Remove(row.Alarm); _clocks.Update(); }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Panel))] private bool _isEditing;
    [ObservableProperty] private string _editTime = "";
    [ObservableProperty] private string _editName = "";
    [ObservableProperty] private bool _editIsReminder;
    [ObservableProperty] private bool _isTimeWrong;
    public ObservableCollection<DayOption> EditDays { get; } = [];

    public sealed partial class DayOption(string name) : ObservableObject
    {
        public string Name => name;
        [ObservableProperty] private bool _isChosen;
        [RelayCommand] private void Toggle() => IsChosen = !IsChosen;
    }

    partial void OnEditTimeChanged(string value) => IsTimeWrong = false;

    [RelayCommand]
    private void NewAlarm()
    {
        (EditTime, EditName, EditIsReminder) = ($"{DateTime.Now.AddHours(1).Hour:00}:00", "", false);
        foreach (var d in EditDays) d.IsChosen = false;
        IsEditing = true;
        Refresh();
    }

    [RelayCommand] private void ChooseKind(string kind) => EditIsReminder = kind == "reminder";
    [RelayCommand] private void CancelEdit() { IsEditing = false; Refresh(); }

    [RelayCommand]
    private void SaveAlarm()
    {
        if (!AlarmText.TryParse(EditTime, out var hour, out var minute)) { IsTimeWrong = true; return; }
        var alarm = new Alarm
        {
            Hour = hour, Minute = minute, Name = EditName.Trim(), IsReminder = EditIsReminder,
            Days = EditDays.Select((d, i) => (d, i)).Where(x => x.d.IsChosen).Select(x => x.i).ToList(),
        };
        alarm.Switch(true, DateTime.Now);
        State.Alarms.Add(alarm);
        State.SortAlarms();
        IsEditing = false;
        _clocks.Update();
    }
}

/// <summary>One alarm in the list.</summary>
public sealed class AlarmRowModel(Alarm alarm, TimeViewModel owner) : ObservableObject
{
    public Alarm Alarm => alarm;
    public string Time => $"{alarm.Hour:00}:{alarm.Minute:00}";
    private string Kind => alarm.IsReminder ? "Hatırlatıcı" : "Alarm";
    public string Name => alarm.Name.Length > 0 ? alarm.Name : Kind;
    public string Info => alarm.SnoozedTo is { } at ? $"Ertelendi, {at:HH\\:mm}" : $"{Kind}, {AlarmText.Days(alarm.Days)}";
    public double TextOpacity => alarm.Due != null ? 1 : 0.5;
    public bool IsOn
    {
        get => alarm.IsOn;
        set { if (value != alarm.IsOn) owner.Switch(alarm, value); }
    }

    public void Delete() => owner.Delete(this);
    public void Refresh() => OnPropertyChanged(string.Empty);
}
