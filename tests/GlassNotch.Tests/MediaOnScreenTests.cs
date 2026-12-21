using GlassNotch.Core.Media;
using Xunit;

namespace GlassNotch.Tests;

public class MediaOnScreenTests
{
    [Fact]
    public void The_playing_app_in_front_is_on_screen()
        => Assert.True(MediaOnScreen.IsShowing("Spotify.exe", "Spotify", "Daft Punk - One More Time", "One More Time"));

    [Fact]
    public void Another_app_in_front_is_not()
        => Assert.False(MediaOnScreen.IsShowing("Spotify.exe", "devenv", "GlassNotch - Microsoft Visual Studio", "One More Time"));

    [Fact]
    public void Nothing_known_about_the_source_is_not()
        => Assert.False(MediaOnScreen.IsShowing(null, "Spotify", "Spotify", "One More Time"));

    [Theory]
    [InlineData("chrome", "chrome", "Lo-fi beats - YouTube - Google Chrome", "Lo-fi beats", true)]   // the video's tab
    [InlineData("chrome", "chrome", "Inbox - Gmail - Google Chrome", "Lo-fi beats", false)]          // another tab
    [InlineData("MSEdge", "msedge", "LO-FI BEATS - YouTube ve 2 sayfa daha - Microsoft Edge", "lo-fi beats", true)]
    [InlineData("308046B0AF4A39CB", "firefox", "News — Mozilla Firefox", "Lo-fi beats", false)]
    public void In_a_browser_only_the_tab_with_the_media_counts(string appId, string process, string title, string media, bool expected)
        => Assert.Equal(expected, MediaOnScreen.IsShowing(appId, process, title, media));

    [Fact]
    public void A_browser_without_a_media_title_counts_by_the_app_alone()
        => Assert.True(MediaOnScreen.IsShowing("chrome", "chrome", "Something - Google Chrome", ""));
}
