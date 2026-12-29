using System.Windows.Media;
using System.Windows.Threading;
using Notchwick.Core.Clocks;
using Notchwick.Core.Settings;

namespace Notchwick.Services;

public enum AnswerLook { Glass, Go, Pause }

public sealed record Answer(string Label, AnswerLook Look, Action? Run = null);

/// <summary>Something is due: the notch widens and shows it.</summary>
/// <param name="Rings">Until answered; otherwise it sounds once.</param>
/// <param name="Stays">Until answered; otherwise it goes away by itself.</param>
public sealed record Announcement(string Title, string Text, bool Rings, bool Stays, params Answer[] Answers)
{
    /// <summary>Of the bell and the edge of the notch; null: the accent, and an edge only while it rings.</summary>
    public Color? Colour { get; init; }
    /// <summary>For one that does not stay.</summary>
    public TimeSpan ShownFor { get; init; } = TimeSpan.FromSeconds(6);
}

/// <summary>What the closed notch shows of a running clock.</summary>
/// <param name="Value">Behind the text: says which way its digits roll.</param>
/// <param name="Share">Of the small ring, 0 to 1.</param>
/// <param name="IsLast">The last seconds: shown a little larger.</param>
public sealed record MiniClock(string Name, string Text, double Value, double Share, bool IsLast)
{
    /// <summary>Of a dot in place of the ring; null shows the ring.</summary>
    public Color? Colour { get; init; }
}

/// <summary>
/// The clocks of the time tab: watches them, saves them and announces what is due, one at a time. Ticks only as often
/// as something changes; with nothing switched on, not at all.
/// </summary>
public sealed class ClockService : IDisposable
{
    /// <summary>Later than this (the computer was asleep or Notchwick closed) it is told as missed instead of ringing.</summary>
    private static readonly TimeSpan MissedAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Later = TimeSpan.FromMinutes(5), LongestRing = TimeSpan.FromMinutes(10);

    private readonly ClockStore _store;
    private readonly AppSettings _settings;
    private readonly Func<bool> _inMeeting;
    private readonly AlarmPlayer _player = new();
    private readonly DispatcherTimer _tick = new(DispatcherPriority.Normal), _end = new();
    private readonly Queue<Announcement> _waiting = new();

    public ClockState State { get; }
    public Announcement? Current { get; private set; }

    /// <summary>A clock was started, changed or ended.</summary>
    public event Action? Changed;
    /// <summary>A second has passed on a running clock.</summary>
    public event Action? Ticked;
    /// <summary><see cref="Current"/> is another one, or none.</summary>
    public event Action? AnnouncementChanged;

    public ClockService(ClockStore store, AppSettings settings, Func<bool> inMeeting)
    {
        (_store, _settings, _inMeeting) = (store, settings, inMeeting);
        State = store.Load();
        _tick.Tick += (_, _) => Check();
        _end.Tick += (_, _) =>
        {
            _end.Stop();
            if (Current?.Stays == false) Reply(null);
            else _player.Stop(); // nobody is there; the notch keeps showing it
        };
    }

    /// <summary>Begins to watch; what was missed is announced now.</summary>
    public void Start() => Check();

    /// <summary>Call after changing <see cref="State"/>.</summary>
    public void Update()
    {
        Save();
        Check();
        Changed?.Invoke();
    }

    private void Save()
    {
        try { _store.Save(State); }
        catch (Exception e) { Log.Error("clocks.save", e); }
    }

    private void Check()
    {
        _tick.Stop();
        DateTime utc = DateTime.UtcNow, local = DateTime.Now;
        var changed = false;
        if (State.Timer.Late(utc) is { } timer) { EndTimer(timer); changed = true; }
        if (State.Pomodoro.Clock.Late(utc) is { } step) { EndStep(step, utc); changed = true; }
        foreach (var alarm in State.Alarms)
            if (alarm.TakeDue(local) is { } late) { Ring(alarm, late, local); changed = true; }

        if (changed) { Save(); Changed?.Invoke(); }
        else Ticked?.Invoke();
        if (NextTick() is { } wait) { _tick.Interval = wait; _tick.Start(); }
    }

    /// <summary>Until the next second is shown or an alarm is due; null when nothing is on.</summary>
    private TimeSpan? NextTick()
    {
        DateTime utc = DateTime.UtcNow, local = DateTime.Now;
        var waits = new List<double>();
        void Second(double toNext) => waits.Add(toNext < 0.01 ? toNext + 1 : toNext);
        if (State.Timer.IsRunning) Second(State.Timer.Left(utc).TotalSeconds % 1);
        if (State.Pomodoro.Clock.IsRunning) Second(State.Pomodoro.Clock.Left(utc).TotalSeconds % 1);
        if (State.Watch.IsRunning) Second(1 - State.Watch.Elapsed(utc).TotalSeconds % 1);
        // Not one long wait for an alarm: the clock may be changed, or the computer sleep, in between.
        if (State.NextAlarm()?.Due is { } due) waits.Add(Math.Clamp((due - local).TotalSeconds, 0, 20));
        return waits.Count == 0 ? null : TimeSpan.FromSeconds(waits.Min() + 0.005);
    }

    // ---- what is due ----

    private void EndTimer(TimeSpan late)
    {
        var (timer, name, length) = (State.Timer, State.Timer.Name, ClockText.Words(State.Timer.Total));
        var at = DateTime.Now - late;
        timer.Stop();
        timer.Name = "";
        if (late > MissedAfter)
        {
            Announce(Missed(name.Length > 0 ? name : "Süre doldu", at));
            return;
        }
        Announce(new(name.Length > 0 ? name : "Süre doldu", name.Length > 0 ? $"{length} doldu" : $"{length}{(length.EndsWith('e') ? "lik" : "lık")} zamanlayıcı", true, true,
            new Answer("5 dk daha", AnswerLook.Glass, () => { if (!timer.IsOn) timer.Start(DateTime.UtcNow, Later, name); }), Stop()));
    }

    private void EndStep(TimeSpan late, DateTime now)
    {
        var p = State.Pomodoro;
        if (late > MissedAfter)
        {
            p.Stop();
            Announce(Missed("Pomodoro turu durdu", DateTime.Now - late));
            return;
        }
        switch (p.Finish(now))
        {
            case PomodoroTurn.BreakStarted:
                Announce(new(p.Step == Pomodoro.StepCount - 1 ? "Uzun mola" : "Mola zamanı", $"{p.Minutes(p.Step)} dakika, mola başladı", false, false,
                    new Answer("Tamam", AnswerLook.Go)));
                break;
            case PomodoroTurn.FocusWaits:
                Announce(new("Mola bitti", $"Sırada odak {p.Step / 2 + 1} / 4", true, true,
                    new Answer("5 dk daha", AnswerLook.Glass, () => { if (p.IsWaiting) p.ExtendBreak(DateTime.UtcNow); }),
                    new Answer("Başla", AnswerLook.Go, () => { if (p.IsWaiting) p.Clock.Toggle(DateTime.UtcNow); })));
                break;
            default:
                Announce(new("Tur tamamlandı", "4 odak bitti", true, true,
                    new Answer("Yeni tur", AnswerLook.Glass, () => { if (!p.IsOn) p.Start(DateTime.UtcNow); }), new Answer("Kapat", AnswerLook.Go)));
                break;
        }
    }

    private void Ring(Alarm alarm, TimeSpan late, DateTime now)
    {
        var kind = alarm.IsReminder ? "Hatırlatıcı" : "Alarm";
        var title = alarm.Name.Length > 0 ? alarm.Name : kind;
        if (late > MissedAfter) { Announce(Missed(title, now - late)); return; }
        var text = $"{alarm.Hour:00}:{alarm.Minute:00}, {(alarm.IsReminder ? "hatırlatıcı" : "alarm")}";
        Announce(alarm.IsReminder
            ? new(title, text, false, false, new Answer("Tamam", AnswerLook.Go))
            : new(title, text, true, true, new Answer("5 dk ertele", AnswerLook.Glass, () => { if (State.Alarms.Contains(alarm)) alarm.Snooze(DateTime.Now, Later); }), Stop()));
    }

    private static Answer Stop() => new("Durdur", AnswerLook.Pause);

    private static Announcement Missed(string title, DateTime at)
    {
        var day = at.Date == DateTime.Now.Date ? "" : at.ToString("d MMMM ", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        return new(title, $"{day}{at:HH\\:mm}, kaçırıldı", false, true, new Answer("Tamam", AnswerLook.Go));
    }

    // ---- telling it ----

    /// <summary>Shows it now, or after the ones before it.</summary>
    public void Announce(Announcement a)
    {
        if (Current != null) { _waiting.Enqueue(a); return; }
        Current = a;
        // Others would hear it in a call: one phrase instead of ringing until it is answered.
        var rings = a.Rings && !_inMeeting();
        _player.Play(Sound, rings);
        _end.Stop();
        if (rings || !a.Stays) { _end.Interval = a.Stays ? LongestRing : a.ShownFor; _end.Start(); }
        AnnouncementChanged?.Invoke();
    }

    /// <summary>The user pressed one of the buttons, or (null) its time is over.</summary>
    public void Reply(Answer? answer)
    {
        if (Current == null) return;
        _end.Stop();
        _player.Stop();
        Current = null;
        answer?.Run?.Invoke();
        if (answer?.Run != null) Update();
        if (Current == null && _waiting.TryDequeue(out var next)) Announce(next); // it replaces this one on screen
        else if (Current == null) AnnouncementChanged?.Invoke();
    }

    private AlarmSound Sound => AlarmSound.Find(_settings.AlarmSound);

    /// <summary>One phrase of the chosen sound, to hear what it is like.</summary>
    public void PlaySample()
    {
        if (Current == null) _player.Play(Sound, loop: false);
    }

    /// <summary>For the closed notch: the timer first, then the pomodoro, then the stopwatch.</summary>
    public MiniClock? Mini()
    {
        var now = DateTime.UtcNow;
        if (State.Timer.IsOn) return Count(State.Timer.Name.Length > 0 ? State.Timer.Name : "Zamanlayıcı", State.Timer);
        if (State.Pomodoro.IsOn) return Count(Pomodoro.NameOf(State.Pomodoro.Step), State.Pomodoro.Clock);
        if (!State.Watch.IsOn) return null;
        var passed = State.Watch.Elapsed(now);
        return new("Kronometre", ClockText.Passed(passed), passed.TotalSeconds, passed.TotalSeconds % 60 / 60, false);

        MiniClock Count(string name, Countdown c)
        {
            var left = c.Left(now);
            return new(name, ClockText.Left(left), left.TotalSeconds, c.Share(now), c.IsRunning && left.TotalSeconds <= 10.05);
        }
    }

    public void Dispose()
    {
        _tick.Stop();
        _end.Stop();
        _player.Dispose();
        Save();
    }
}
