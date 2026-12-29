using System.Net;
using Notchwick.Core.Drawer;
using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public sealed class DrawerListTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("drawer").FullName;
    public void Dispose() => Directory.Delete(_folder, true);

    private string Make(string name, int size = 10)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, new byte[size]);
        return path;
    }

    [Fact]
    public void Adds_files_once_and_leaves_out_folders_and_missing_ones()
    {
        var list = new DrawerList();
        var a = Make("a.txt");
        Assert.Equal(new AddResult(1, 1, 1), list.Add([a, a.ToUpperInvariant(), _folder, Path.Combine(_folder, "yok.txt")]));
        Assert.Equal("a.txt", Assert.Single(list.Items).Name);
    }

    [Fact]
    public void Cleared_files_come_back_in_front_without_doubles()
    {
        var list = new DrawerList();
        string a = Make("a.txt"), b = Make("b.txt"), c = Make("c.txt");
        list.Add([a, b]);
        var before = list.Clear();
        Assert.Empty(list.Items);
        list.Add([c, b]);
        list.Restore(before);
        Assert.Equal(["a.txt", "c.txt", "b.txt"], list.Items.Select(i => i.Name));
    }

    [Fact]
    public void Refresh_reads_new_sizes_and_names_what_is_gone()
    {
        var list = new DrawerList();
        string a = Make("a.txt"), b = Make("b.txt");
        list.Add([a, b]);
        Make("a.txt", 25);
        File.Delete(b);
        Assert.Equal(["b.txt"], list.Refresh());
        Assert.Equal(25, list.Items[0].Size);
    }

    [Theory]
    [InlineData("Tatil.JPG", FileKind.Image)]
    [InlineData("klip.mov", FileKind.Video)]
    [InlineData("Sunum.pdf", FileKind.Document)]
    [InlineData("adsız", FileKind.Document)]
    public void Kind_follows_the_extension(string name, FileKind kind) => Assert.Equal(kind, new DrawerItem(name, name, 1).Kind);
}

public class DrawerTextTests
{
    [Theory]
    [InlineData(0, "0 KB")]
    [InlineData(12, "1 KB")]
    [InlineData(300 * 1024, "300 KB")]
    [InlineData(4_404_019, "4,2 MB")]
    [InlineData(5 * 1024 * 1024, "5 MB")]
    [InlineData(86 * 1024 * 1024, "86 MB")]
    [InlineData(1024 * 1024 - 1, "1 MB")]
    [InlineData(3_221_225_472, "3 GB")]
    public void Size(long bytes, string text) => Assert.Equal(text, FileSizeText.Format(bytes));

    [Fact]
    public void Same_names_are_numbered_without_hitting_another_file() =>
        Assert.Equal(["a.txt", "A (3).txt", "a (2).txt", "b"], UniqueNames.For(["a.txt", "A.txt", "a (2).txt", "b"]));

    [Fact]
    public void Page_does_not_let_a_file_name_become_markup()
    {
        var page = PhonePage.Render([new DrawerItem("x", "<img src=x onerror=alert(1)>.txt", 5)], Look("black", "#0067C0"), "n");
        Assert.DoesNotContain("<img", page);
        Assert.Contains("&lt;img", page);
    }

    internal static PageLook Look(string theme, string accent) =>
        new(ThemeCatalog.Find(theme), AccentShades.For(accent, ThemeCatalog.Find(theme)));

    public static TheoryData<string, string> Looks()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in ThemeCatalog.All)
            foreach (var accent in new[] { "#0067C0", "#FFFF00", "#101010", "#808080" }) data.Add(theme.Key, accent);
        return data;
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void Page_looks_like_the_chosen_theme_and_stays_readable(string theme, string accent)
    {
        var look = Look(theme, accent);
        var page = PhonePage.Render([new DrawerItem("a", "a", 5)], look, "n");
        var t = look.Theme;
        Assert.Contains($"--bg:{t.Background};--card:{t.Tile};--ink:{t.Text};--soft:{t.SubText};--ac:{look.Accent.Color};--on:{look.Accent.On}}}", page);
        Assert.True(Contrast.Ratio(t.Text, t.Tile) >= 4.5);
        Assert.True(Contrast.Ratio(t.SubText, t.Tile) >= 4.5, $"sub text {Contrast.Ratio(t.SubText, t.Tile):0.0}");
        Assert.True(Contrast.Ratio(look.Accent.On, look.Accent.Color) >= 4.5);
        Assert.True(Contrast.Ratio(look.Accent.Color, t.Tile) >= 2, $"accent {Contrast.Ratio(look.Accent.Color, t.Tile):0.0}");
    }

    [Fact]
    public void Only_the_name_at_the_top_uses_the_cover_typeface() =>
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(PhonePage.Render([new DrawerItem("a", "a", 5)], Look("black", "#0067C0"), "n"), "Boldonse,"));
}

public class TransferProgressTests
{
    [Fact]
    public void A_broken_download_starts_again_a_finished_one_stays()
    {
        var p = new TransferProgress([100, 300]);
        p.Begin([1]);
        p.Report(1, 150);
        Assert.Equal(0.375, p.Read().Total);
        p.End([1], delivered: false);
        Assert.Equal(0, p.Read().Total);
        p.Begin([0]);
        p.Report(0, 100);
        Assert.False(p.AllDelivered); // written, not confirmed
        p.End([0], delivered: true);
        p.Begin([0, 1]);
        Assert.Equal(1, p.Read().Files[0]);
        p.End([0, 1], delivered: true);
        Assert.True(p.AllDelivered);
        Assert.Equal(0, p.Active);
    }

    [Fact]
    public void Order_is_that_of_the_phone()
    {
        var p = new TransferProgress([1, 1, 1]);
        p.Begin([2]);
        Assert.Equal([2, 0, 1], p.Order());
    }

    [Fact]
    public void An_empty_file_counts_once_fetched()
    {
        var p = new TransferProgress([0]);
        Assert.Equal(0, p.Read().Total);
        p.Begin([0]);
        p.End([0], true);
        Assert.Equal(1, p.Read().Total);
    }
}

public class RingTests
{
    private static readonly long[] Sizes = [4_200, 12_600, 86_000, 300];

    [Fact]
    public void Position_has_no_gap_where_one_file_ends_and_the_next_begins()
    {
        var ring = new RingLayout(Sizes);
        double before = 0;
        for (var i = 1; i <= 10_000; i++)
        {
            var at = ring.Position(i / 10_000.0);
            Assert.InRange(at - before, 0, 0.0035);
            before = at;
        }
        Assert.Equal(1, before);
    }

    [Fact]
    public void Small_files_keep_a_visible_share()
    {
        var marks = new RingLayout(Sizes).Marks;
        Assert.Equal(4, marks.Count);
        Assert.InRange(1 - marks[3], 0.05, 0.1);
        Assert.Empty(new RingLayout([5]).Marks);
        Assert.Empty(new RingLayout(Enumerable.Repeat(1L, 13).ToArray()).Marks);
    }

    /// <summary>The complaint this was made for: the bead jumped between two files.</summary>
    [Fact]
    public void Bead_never_jumps_or_goes_back_even_when_data_arrives_in_bursts()
    {
        var ring = new RingLayout(Sizes);
        var motion = new RingMotion(animate: true);
        double before = 0, done = 0;
        var merged = 0.0;
        var frames = 0;
        for (; !motion.IsComplete; frames++)
        {
            Assert.True(frames < 3000, "never finished");
            if (frames % 40 == 0) done = Math.Min(1, done + 0.13);
            motion.Step(1 / 60.0, ring, done, done >= 1);
            Assert.InRange(motion.Place - before, -0.0005, 0.02);
            before = motion.Place;
            merged = Math.Max(merged, motion.Merge);
        }
        Assert.InRange(merged, 0.5, 1);
        Assert.Equal(1, motion.Shown, 2);
    }

    [Fact]
    public void Does_not_end_before_everything_arrived()
    {
        var motion = new RingMotion(animate: false);
        for (var i = 0; i < 600; i++) motion.Step(1 / 60.0, new RingLayout([5]), 1, finished: false);
        Assert.Equal(0, motion.Fill);
        Assert.Equal(1, motion.Place, 3);
    }
}

public class LanAddressTests
{
    private static LanCandidate At(string ip, bool gateway = true, bool wifi = false, bool tunnel = false, bool? isPublic = false) =>
        new(IPAddress.Parse(ip), gateway, wifi, tunnel, isPublic);

    [Fact]
    public void Skips_virtual_adapters_and_vpn_and_prefers_wifi()
    {
        var (address, problem) = LanAddress.Choose([At("172.20.0.1", gateway: false), At("10.8.0.2", tunnel: true), At("192.168.1.5"), At("192.168.1.102", wifi: true)]);
        Assert.Equal("192.168.1.102", address!.ToString());
        Assert.Equal(LanAddress.Problem.None, problem);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)] // not known: treated as public
    public void Shares_nothing_on_a_public_network(bool? isPublic) =>
        Assert.Equal((null, LanAddress.Problem.PublicNetwork), LanAddress.Choose([At("192.168.1.5", isPublic: isPublic)]));

    [Fact]
    public void Never_uses_an_address_reachable_from_the_internet() =>
        Assert.Equal((null, LanAddress.Problem.NoNetwork), LanAddress.Choose([At("85.1.2.3"), At("172.32.0.1")]));
}
