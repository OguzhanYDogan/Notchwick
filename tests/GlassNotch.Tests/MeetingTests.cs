using GlassNotch.Core.Meetings;
using Xunit;

namespace GlassNotch.Tests;

public class MeetingTests
{
    [Theory]
    [InlineData("ms-teams", true)]
    [InlineData("Teams", true)]
    [InlineData("Zoom", true)]
    [InlineData("Discord.exe", true)]
    [InlineData("slack", true)]
    [InlineData("chrome", true)]
    [InlineData("spotify", false)]
    [InlineData("devenv", false)]
    [InlineData("", false)]
    public void Knows_the_meeting_apps(string process, bool expected)
        => Assert.Equal(expected, MeetingApps.IsMeetingApp(process));

    [Theory]
    [InlineData("msedge", true)]
    [InlineData("ms-teams", false)]
    public void Knows_the_browsers(string process, bool expected)
        => Assert.Equal(expected, MeetingApps.IsBrowser(process));

    [Theory]
    [InlineData(0, 0.8, 0.8)]     // rises at once
    [InlineData(0.8, 0, 0.6)]     // falls gently
    [InlineData(0.8, 0.9, 0.9)]
    [InlineData(0.01, 0, 0)]      // a trace goes to rest
    [InlineData(0.5, 1.4, 1)]     // clamped
    public void Wave_rises_fast_and_falls_slowly(double current, double peak, double expected)
        => Assert.Equal(expected, WaveLevel.Next(current, peak), 6);

    [Theory]
    [InlineData(true, false, true, false, MiniContent.Meeting)] // a call wins over music
    [InlineData(true, true, true, false, MiniContent.Media)]    // the call is on screen: music shows
    [InlineData(true, true, false, false, MiniContent.None)]
    [InlineData(false, false, true, false, MiniContent.Media)]
    [InlineData(false, false, true, true, MiniContent.None)]    // the player is on screen
    [InlineData(false, false, false, false, MiniContent.None)]
    public void Picks_what_the_collapsed_notch_shows(bool inMeeting, bool meetingOnScreen, bool playing, bool mediaOnScreen, MiniContent expected)
        => Assert.Equal(expected, MiniMode.Resolve(inMeeting, meetingOnScreen, playing, mediaOnScreen));

    [Theory]
    [InlineData(0.005, 0)]     // the mic's background hiss is silence
    [InlineData(0.019, 0)]
    [InlineData(0.04, 0.3)]    // quiet speech still shows: sqrt(0.04) * 1.5
    [InlineData(0.25, 0.75)]
    [InlineData(0.9, 1)]       // clamped
    public void FromPeak_ignores_hiss_and_lifts_quiet_voices(double peak, double expected)
        => Assert.Equal(expected, WaveLevel.FromPeak(peak), 6);
}

public class MeetingResumeTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 16, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime TeamsStarted = Now.AddHours(-3);
    private static readonly SavedMeeting Saved = new(36268, TeamsStarted, Now.AddMinutes(-40), Now.AddSeconds(-20));

    [Fact]
    public void A_call_seen_moments_ago_keeps_its_start()
        => Assert.Equal(Now.AddMinutes(-40), MeetingResume.StartOf(Saved, 36268, TeamsStarted, Now));

    [Fact]
    public void Nothing_saved_starts_now() => Assert.Equal(Now, MeetingResume.StartOf(null, 36268, TeamsStarted, Now));

    [Fact]
    public void Another_app_starts_now() => Assert.Equal(Now, MeetingResume.StartOf(Saved, 999, TeamsStarted, Now));

    [Fact]
    public void A_reused_process_id_starts_now() // Teams restarted and got the same id
        => Assert.Equal(Now, MeetingResume.StartOf(Saved, 36268, Now.AddMinutes(-1), Now));

    [Fact]
    public void A_call_last_seen_long_ago_starts_now() // GlassNotch was closed; that call may have ended
        => Assert.Equal(Now, MeetingResume.StartOf(Saved with { SeenUtc = Now.AddMinutes(-3) }, 36268, TeamsStarted, Now));

    [Fact]
    public void A_start_in_the_future_starts_now() // the clock was turned back
        => Assert.Equal(Now, MeetingResume.StartOf(Saved with { StartedUtc = Now.AddMinutes(5) }, 36268, TeamsStarted, Now));
}

public class MeetingStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-meeting-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Saved_call_loads_back()
    {
        var m = new SavedMeeting(36268, new DateTime(2026, 12, 21, 13, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 21, 15, 20, 0, DateTimeKind.Utc), new DateTime(2026, 12, 21, 15, 59, 40, DateTimeKind.Utc));
        new MeetingStore(_dir).Save(m);
        Assert.Equal(m, new MeetingStore(_dir).Load());
    }

    [Fact]
    public void Cleared_call_is_gone()
    {
        var store = new MeetingStore(_dir);
        store.Save(new SavedMeeting(1, DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow));
        store.Clear();
        Assert.Null(store.Load());
    }

    [Fact]
    public void Missing_file_is_no_call() => Assert.Null(new MeetingStore(_dir).Load());

    [Fact]
    public void Corrupt_file_is_no_call()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "meeting.json"), "{ not json");
        Assert.Null(new MeetingStore(_dir).Load());
    }
}

public class TeamsMicButtonTests
{
    [Theory]
    [InlineData("Mikrofonun sesini aç", true)]      // the button offers what a click would do
    [InlineData("Mikrofonu sessize al", false)]
    [InlineData("Unmute mic", true)]
    [InlineData("Mute mic", false)]
    [InlineData("Unmute (Ctrl+Shift+M)", true)]
    public void Tells_the_state_from_what_the_button_offers(string name, bool muted)
        => Assert.Equal(muted, TeamsMicButton.IsMuted(name));

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Mikrofon kullanılamıyor")]
    [InlineData("Stummschalten")]                   // a language it does not know
    public void Unknown_text_is_no_answer(string? name) => Assert.Null(TeamsMicButton.IsMuted(name));
}
