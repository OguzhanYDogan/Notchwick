using System.Diagnostics;

namespace Notchwick.Services;

/// <summary>
/// Lets "Notchwick.exe --quit" close the running copy the same way the tray's Çıkış does, so everything changed
/// in Windows is put back. The installer uses it before it replaces or removes the files.
/// </summary>
public sealed class QuitSignal : IDisposable
{
    private const string Name = "Notchwick.Quit";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly EventWaitHandle _event = new(false, EventResetMode.AutoReset, Name);
    private readonly RegisteredWaitHandle _wait;

    /// <param name="quit">Called once, on a background thread.</param>
    public QuitSignal(Action quit) =>
        _wait = ThreadPool.RegisterWaitForSingleObject(_event, (_, _) => quit(), null, Timeout.Infinite, executeOnlyOnce: true);

    /// <summary>Asks the running copy to close and waits for it. True when none is left.</summary>
    public static bool Send()
    {
        using var me = Process.GetCurrentProcess();
        var others = Process.GetProcessesByName(me.ProcessName)
            .Where(p => p.Id != me.Id && p.SessionId == me.SessionId).ToList();
        if (others.Count == 0) return true;
        if (!EventWaitHandle.TryOpenExisting(Name, out var signal)) return false;
        using (signal) signal.Set();
        var clock = Stopwatch.StartNew();
        return others.All(p => p.WaitForExit(Patience - clock.Elapsed is { Ticks: > 0 } left ? left : TimeSpan.Zero));
    }

    public void Dispose()
    {
        _wait.Unregister(null);
        _event.Dispose();
    }
}
