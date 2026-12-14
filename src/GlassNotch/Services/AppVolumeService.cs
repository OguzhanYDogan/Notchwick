using System.Diagnostics;
using GlassNotch.Core.Media;
using NAudio.CoreAudioApi;

namespace GlassNotch.Services;

/// <summary>
/// Per-app volume on the default output device (the same sessions the Windows volume mixer shows).
/// An app can own several sessions (browsers do), so reads take the loudest and writes set them all.
/// </summary>
public sealed class AppVolumeService
{
    private readonly MMDeviceEnumerator _enumerator = new();

    /// <summary>Volume in [0, 1] of the app behind <paramref name="appId"/>, or null when it has no audio session.</summary>
    public float? Get(string? appId)
    {
        float? best = null;
        foreach (var s in Sessions(appId))
        {
            var v = s.SimpleAudioVolume.Volume;
            if (best == null || v > best) best = v;
        }
        return best;
    }

    public void Set(string? appId, float volume)
    {
        volume = Math.Clamp(volume, 0f, 1f);
        foreach (var s in Sessions(appId))
        {
            try { s.SimpleAudioVolume.Volume = volume; }
            catch (Exception e) { Log.Error("appvolume.set", e); }
        }
    }

    /// <summary>Whether the app is muted in the volume mixer (all of its sessions), or null when it has no audio session.</summary>
    public bool? GetMute(string? appId)
    {
        bool? all = null;
        foreach (var s in Sessions(appId))
            all = (all ?? true) && s.SimpleAudioVolume.Mute;
        return all;
    }

    /// <summary>Mutes or unmutes the app without touching its volume level.</summary>
    public void SetMute(string? appId, bool mute)
    {
        foreach (var s in Sessions(appId))
        {
            try { s.SimpleAudioVolume.Mute = mute; }
            catch (Exception e) { Log.Error("appvolume.mute", e); }
        }
    }

    private IEnumerable<AudioSessionControl> Sessions(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) yield break;
        SessionCollection sessions;
        try
        {
            var device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            device.AudioSessionManager.RefreshSessions();
            sessions = device.AudioSessionManager.Sessions;
        }
        catch (Exception e) { Log.Error("appvolume.sessions", e); yield break; }

        for (var i = 0; i < sessions.Count; i++)
        {
            var s = sessions[i];
            if (s.IsSystemSoundsSession) continue;
            if (AppIdMatch.Matches(appId, ProcessName(s.GetProcessID))) yield return s;
        }
    }

    private static string ProcessName(uint pid)
    {
        if (pid == 0) return "";
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return ""; }
    }
}
