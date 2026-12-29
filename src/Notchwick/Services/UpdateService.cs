using System.Net.Http;
using System.Windows.Threading;
using Notchwick.Core.Settings;
using Notchwick.Core.Updates;

namespace Notchwick.Services;

/// <summary>
/// Asks GitHub once a day which version is the latest, unless that is switched off. It only tells: downloading is up to
/// the user. The request carries nothing about the user or the version in use.
/// </summary>
public sealed class UpdateService : IDisposable
{
    private const string Address = "https://api.github.com/repos/OguzhanYDogan/Notchwick/releases/latest";

    private readonly UpdateStore _store;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(30) }; // not in the middle of signing in
    private readonly CancellationTokenSource _end = new();
    private UpdateState _state;

    public event Action? Changed;

    public bool IsChecking { get; private set; }
    /// <summary>The last attempt did not get an answer.</summary>
    public bool Failed { get; private set; }
    /// <summary>Local time of the last answer.</summary>
    public DateTime? CheckedAt => _state.CheckedAt?.ToLocalTime();

    /// <summary>The newer version; null when there is none, or it is not to be told.</summary>
    public Release? Newer => _settings.CheckForUpdates && _state.Latest?.IsNewerThan(AppInfo.Version) == true ? _state.Latest : null;

    public UpdateService(UpdateStore store, AppSettings settings)
    {
        (_store, _settings, _state) = (store, settings, store.Load());
        _tick.Tick += async (_, _) =>
        {
            _tick.Interval = TimeSpan.FromHours(1);
            if (_settings.CheckForUpdates && _state.IsDue(DateTime.UtcNow)) await CheckAsync();
        };
    }

    public void Start() => _tick.Start();

    /// <summary>Call after the switch was changed.</summary>
    public void SettingChanged()
    {
        Changed?.Invoke();
        if (_settings.CheckForUpdates && _state.IsDue(DateTime.UtcNow)) _ = CheckAsync();
    }

    public async Task CheckAsync()
    {
        if (IsChecking) return;
        IsChecking = true;
        Changed?.Invoke();
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 1 << 20 };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Notchwick"); // GitHub refuses requests without a name
            var latest = Release.Parse(await http.GetStringAsync(Address, _end.Token));
            Failed = latest == null;
            if (latest != null)
            {
                _state = new(DateTime.UtcNow, latest);
                _store.Save(_state);
            }
        }
        catch (OperationCanceledException) when (_end.IsCancellationRequested) { return; }
        catch (Exception e) // offline, mostly: asked again in an hour
        {
            Failed = true;
            if (e is not (HttpRequestException or OperationCanceledException)) Log.Error("update.check", e);
        }
        finally { IsChecking = false; }
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _tick.Stop();
        _end.Cancel();
    }
}
