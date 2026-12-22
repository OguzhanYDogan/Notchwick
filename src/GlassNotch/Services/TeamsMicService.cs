using System.Diagnostics;
using System.Windows.Automation;
using System.Windows.Threading;
using GlassNotch.Core.Meetings;

namespace GlassNotch.Services;

/// <summary>
/// Whether you are muted in a Teams call, read from the microphone button in its window through UI Automation:
/// Teams keeps the microphone open while muted, so the sound does not tell. Reads once a second on a background
/// thread, only between <see cref="Start"/> and <see cref="Stop"/>. Nothing is clicked and only that button is read.
/// </summary>
public sealed class TeamsMicService : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    /// <summary>A found button is re-read cheaply; the windows are searched again this often (the compact window
    /// comes and goes with its own button).</summary>
    private const int ReadsPerSearch = 5;

    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private CancellationTokenSource? _run;

    /// <summary>Muted, not muted, or null when it cannot be read. Keeps the last answer while no window shows the button.</summary>
    public bool? IsMuted { get; private set; }

    /// <summary>Raised on the UI thread.</summary>
    public event Action? Changed;

    public void Start(string processName)
    {
        if (_run != null) return;
        _run = new CancellationTokenSource();
        var token = _run.Token;
        _ = Task.Run(() => Loop(processName, token));
    }

    public void Stop()
    {
        _run?.Cancel();
        _run = null;
    }

    /// <summary>Another call, or none: the old answer no longer holds.</summary>
    public void Reset()
    {
        Stop();
        Set(null);
    }

    private async Task Loop(string processName, CancellationToken token)
    {
        AutomationElement? button = null;
        for (var n = 0; !token.IsCancellationRequested; n++)
        {
            bool? muted = null;
            try
            {
                if (button == null || n % ReadsPerSearch == 0) button = Find(processName);
                muted = TeamsMicButton.IsMuted(button?.Current.Name);
            }
            catch (ElementNotAvailableException) { button = null; } // its window closed: search next time
            catch (Exception e) { button = null; Log.Error("teams.mic", e); return; }

            if (muted != null)
                _ = _ui.BeginInvoke(() => { if (!token.IsCancellationRequested) Set(muted); });
            try { await Task.Delay(Interval, token).ConfigureAwait(false); }
            catch (OperationCanceledException) { return; }
        }
    }

    private static AutomationElement? Find(string processName)
    {
        var byId = new PropertyCondition(AutomationElement.AutomationIdProperty, TeamsMicButton.AutomationId);
        foreach (var process in Process.GetProcessesByName(processName))
        {
            using (process)
            {
                var windows = AutomationElement.RootElement.FindAll(TreeScope.Children,
                    new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id));
                foreach (AutomationElement window in windows)
                {
                    try { if (window.FindFirst(TreeScope.Descendants, byId) is { } found) return found; }
                    catch (ElementNotAvailableException) { /* closed meanwhile */ }
                }
            }
        }
        return null;
    }

    private void Set(bool? muted)
    {
        if (muted == IsMuted) return;
        IsMuted = muted;
        Changed?.Invoke();
    }

    public void Dispose() => Stop();
}
