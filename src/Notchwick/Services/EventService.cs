using System.Windows.Media;
using System.Windows.Threading;
using Notchwick.Core.Calendar;

namespace Notchwick.Services;

/// <summary>The calendar's events: keeps them, tells them in time and counts down to the next one in the closed notch.</summary>
public sealed class EventService : IDisposable
{
    private static readonly TimeSpan ShownFor = TimeSpan.FromSeconds(20);

    private readonly EventStore _store;
    private readonly Action<Announcement> _announce;
    private readonly List<CalendarEvent> _events;
    private readonly DispatcherTimer _tick = new();

    public IReadOnlyList<CalendarEvent> All => _events;

    /// <summary>What <see cref="Mini"/> tells may be different.</summary>
    public event Action? Changed;

    public EventService(EventStore store, Action<Announcement> announce)
    {
        (_store, _announce) = (store, announce);
        _events = store.Load();
        _tick.Tick += (_, _) => Check();
    }

    /// <summary>Begins to watch; what was missed and is still going on is told now.</summary>
    public void Start() => Check();

    public void Put(CalendarEvent e)
    {
        var i = _events.FindIndex(x => x.Id == e.Id);
        e = EventReminder.Written(e, i >= 0 ? _events[i] : null, DateTime.Now);
        if (i >= 0) _events[i] = e; else _events.Add(e);
        Save();
        Check();
    }

    public void Remove(Guid id)
    {
        if (_events.RemoveAll(e => e.Id == id) == 0) return;
        Save();
        Check();
    }

    private void Save()
    {
        try { _store.Save(_events); }
        catch (Exception ex) { Log.Error("calendar.save", ex); }
    }

    private void Check()
    {
        _tick.Stop();
        var now = DateTime.Now;
        var told = new List<Announcement>();
        var changed = false;
        for (var i = 0; i < _events.Count; i++)
        {
            var (e, notice) = EventReminder.Take(_events[i], now);
            if (e == _events[i]) continue;
            _events[i] = e;
            changed = true;
            if (notice != null) told.Add(Tell(e, notice));
        }
        if (changed) Save();
        Changed?.Invoke();
        foreach (var a in told) _announce(a);

        // Not one long wait: the clock may be changed, or the computer sleep, in between.
        var waits = _events.Select(EventReminder.Next).OfType<DateTime>().Select(at => (at - now).TotalSeconds).ToList();
        if (EventReminder.Coming(_events, now) is { } coming)
            waits.Add((coming.Date.ToDateTime(coming.Start) - now).TotalSeconds % 60);
        if (waits.Count == 0) return;
        _tick.Interval = TimeSpan.FromSeconds(Math.Clamp(waits.Min(), 0, 20) + 0.02);
        _tick.Start();
    }

    private Announcement Tell(CalendarEvent e, ReminderNotice notice)
    {
        var at = TimeInput.Format(e.Start);
        var ok = new Answer("Tamam", AnswerLook.Go);
        var (text, answers) = notice.Moment switch
        {
            ReminderMoment.Ahead => ($"{EventReminder.Label(notice.Minutes)} sonra, {at}",
                new[] { new Answer("Vaktinde de", AnswerLook.Glass, () => TellAgain(e.Id)), ok }),
            ReminderMoment.Starting => ($"Şimdi başlıyor, {at}", new[] { ok }),
            _ => ($"Başladı, {at}", new[] { ok }),
        };
        return new(e.Title, text, false, false, answers) { Colour = ColourOf(e.Color), ShownFor = ShownFor };
    }

    private void TellAgain(Guid id)
    {
        var i = _events.FindIndex(e => e.Id == id);
        if (i < 0) return;
        _events[i] = _events[i] with { Again = true };
        Save();
        Check();
    }

    /// <summary>An event's colour as it is drawn on the theme that is on.</summary>
    public static Color ColourOf(string? key)
        => EventColors.Hex(key) is { } hex ? ThemeService.Visible(ThemeService.ToColor(hex)) : ThemeService.ToColor(ThemeService.Accent.Color);

    /// <summary>For the closed notch: the minutes to the next event, once its reminder has come.</summary>
    public MiniClock? Mini()
    {
        var now = DateTime.Now;
        if (EventReminder.Coming(_events, now) is not { } e) return null;
        var minutes = EventReminder.MinutesTo(e, now);
        return new(e.Title, $"{minutes} dk", minutes, 0, false) { Colour = ColourOf(e.Color) };
    }

    public void Dispose() => _tick.Stop();
}
