using System.Text.Json;
using Notchwick.Core.Updates;

namespace Notchwick.Tests;

public class UpdateTests
{
    private static string Answer(string tag, string body = "", bool draft = false, bool trial = false)
        => JsonSerializer.Serialize(new { tag_name = tag, body, draft, prerelease = trial, html_url = "https://example.com" });

    [Theory]
    [InlineData("1.6.0", "1.5.0", true)]
    [InlineData("1.10.0", "1.9.3", true)]
    [InlineData("1.5.0", "1.5.0", false)]
    [InlineData("1.4.9", "1.5.0", false)]
    [InlineData("1.6.0", "", false)]
    public void Compares_numbers_not_text(string latest, string current, bool newer)
        => Assert.Equal(newer, Release.Parse(Answer("v" + latest))!.IsNewerThan(current));

    [Fact]
    public void Drafts_trials_and_other_answers_are_ignored()
    {
        Assert.Null(Release.Parse(Answer("v1.6.0", draft: true)));
        Assert.Null(Release.Parse(Answer("v1.6.0", trial: true)));
        Assert.Null(Release.Parse(Answer("v1.6.0-beta")));
        foreach (var text in new[] { "", "[]", "null", "{}", "<html>", """{"tag_name":5}""" }) Assert.Null(Release.Parse(text));
    }

    [Fact]
    public void Takes_the_first_points_in_a_few_words()
    {
        var body = """
            Giriş cümlesi.
            ## Yenilikler
            - **Zamanlayıcı:** Cam halkayı çevirerek kurun.
            - Yeni [ayar sayfası](https://example.com) ve `kısayol`.
            * **Üç alarm sesi:** Damla.
            - Dördüncü
            """.Replace("\n", "\r\n");
        Assert.Equal(["Zamanlayıcı", "Yeni ayar sayfası ve kısayol", "Üç alarm sesi"], Release.Parse(Answer("v1.6.0", body))!.Notes);
        Assert.Empty(Release.NotesOf("## What's Changed\n* feat: x by @y in https://example.com"));
        Assert.Equal(60, Assert.Single(Release.NotesOf("- " + new string('a', 200))).Length);
    }

    [Fact]
    public void Asks_once_a_day()
    {
        var now = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(new UpdateState().IsDue(now));
        Assert.False(new UpdateState(now.AddHours(-23)).IsDue(now));
        Assert.True(new UpdateState(now.AddHours(-24)).IsDue(now));
        Assert.True(new UpdateState(now.AddDays(40)).IsDue(now));
    }

    [Fact]
    public void Remembers_what_it_found()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var store = new UpdateStore(folder);
            Assert.Null(store.Load().CheckedAt);
            var at = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
            store.Save(new(at, new("1.6.0", ["Bir", "İki"])));
            Assert.Equal(at, store.Load().CheckedAt!.Value.ToUniversalTime());
            Assert.Equal(["Bir", "İki"], store.Load().Latest!.Notes);
            foreach (var broken in new[] { "{", "null", """{"Latest":{}}""" })
            {
                File.WriteAllText(Path.Combine(folder, "update.json"), broken);
                Assert.Null(store.Load().Latest);
            }
        }
        finally { Directory.Delete(folder, true); }
    }
}
