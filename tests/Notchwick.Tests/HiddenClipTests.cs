using Notchwick.Core.Clipboard;

namespace Notchwick.Tests;

public class HiddenClipTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-hidden-" + Guid.NewGuid());

    private static ClipItem Text(string t) => new(Guid.NewGuid(), ClipKind.Text, t, null, DateTime.Now, false);

    private static (ClipboardHistory History, Guid Id) WithHidden(string text = "s3cret", string label = "VPN")
    {
        var h = new ClipboardHistory(10);
        var id = h.Add(Text(text)).Id;
        h.Hide(id, label);
        return (h, id);
    }

    [Fact]
    public void Hide_NamesAndPinsTheEntry()
    {
        var (h, _) = WithHidden(label: "  VPN  ");
        var item = Assert.Single(h.Items);
        Assert.True(item.Hidden);
        Assert.True(item.Pinned);
        Assert.Equal("VPN", item.Label);
        Assert.Equal("s3cret", item.Text);
    }

    [Fact]
    public void Hide_WithoutAName_StillHides()
    {
        var (h, _) = WithHidden(label: "  ");
        Assert.True(Assert.Single(h.Items).Hidden);
        Assert.Equal(ClipboardHistory.UnnamedLabel, h.Items[0].Label);
    }

    [Fact]
    public void Hide_Again_Renames()
    {
        var (h, id) = WithHidden();
        h.Hide(id, "Ofis");
        Assert.Equal("Ofis", Assert.Single(h.Items).Label);
    }

    [Fact]
    public void Hide_IgnoresImages()
    {
        var h = new ClipboardHistory(10);
        var id = h.Add(new ClipItem(Guid.NewGuid(), ClipKind.Image, null, "a.png", DateTime.Now, false)).Id;
        h.Hide(id, "VPN");
        Assert.False(Assert.Single(h.Items).Hidden);
    }

    [Fact]
    public void Unhide_ShowsTheEntryAndKeepsItPinned()
    {
        var (h, id) = WithHidden();
        h.Unhide(id);
        var item = Assert.Single(h.Items);
        Assert.False(item.Hidden);
        Assert.True(item.Pinned);
    }

    [Fact]
    public void TogglePin_LeavesAHiddenEntryPinned()
    {
        var (h, id) = WithHidden();
        h.TogglePin(id);
        Assert.True(Assert.Single(h.Items).Pinned);
    }

    [Fact]
    public void Add_SameText_StaysHidden()
    {
        var (h, _) = WithHidden();
        h.Add(Text("s3cret"));
        Assert.Equal("VPN", Assert.Single(h.Items).Label);
    }

    [Fact]
    public void Search_FindsAHiddenEntryByNameButNotByContent()
    {
        var (h, _) = WithHidden();
        Assert.Single(h.Search("vpn"));
        Assert.Empty(h.Search("s3c"));
    }

    [Fact]
    public void ClearUnpinned_KeepsHidden()
    {
        var (h, _) = WithHidden();
        h.ClearUnpinned();
        Assert.Single(h.Items);
    }

    [Fact]
    public void Store_KeepsTheName()
    {
        var (h, _) = WithHidden();
        new ClipboardStore(_dir).Save(h.Items);
        Assert.Equal(h.Items[0], Assert.Single(new ClipboardStore(_dir).Load()));
    }

    /// <summary>1.0 wrote no name at all.</summary>
    [Fact]
    public void Store_ReadsAHistoryWithoutNames()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "clipboard.json"),
            """[{"Id":"6f9619ff-8b86-d011-b42d-00c04fc964ff","Kind":0,"Text":"a","ImageFile":null,"CopiedAt":"2026-12-09T10:00:00","Pinned":true}]""");
        Assert.False(Assert.Single(new ClipboardStore(_dir).Load()).Hidden);
    }

    /// <summary>ClipItem is a record: its text must not reach a log or a tooltip through ToString.</summary>
    [Fact]
    public void ToString_DoesNotContainHiddenText() => Assert.DoesNotContain("s3cret", WithHidden().History.Items[0].ToString());

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
