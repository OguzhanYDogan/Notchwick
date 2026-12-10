using GlassNotch.Core.Media;
using Xunit;

namespace GlassNotch.Tests;

public class AppIdMatchTests
{
    [Theory]
    [InlineData("Spotify.exe", "Spotify")]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "Spotify")]
    [InlineData("Chrome", "chrome")]
    [InlineData("MSEdge", "msedge")]
    [InlineData("vlc.exe", "VLC")]
    [InlineData("308046B0AF4A39CB", "firefox")]
    public void Matches_media_source_to_its_process(string appId, string process) =>
        Assert.True(AppIdMatch.Matches(appId, process));

    [Theory]
    [InlineData("Spotify.exe", "chrome")]
    [InlineData("MSEdge", "explorer")]
    [InlineData("", "Spotify")]
    [InlineData("Spotify.exe", "")]
    [InlineData("a.exe", "audiodg")]
    [InlineData("MSEdge", "msedgewebview2")]
    [InlineData("Spotify.exe", "SpotifyLauncher")]
    public void Does_not_match_other_processes(string appId, string process) =>
        Assert.False(AppIdMatch.Matches(appId, process));
}
