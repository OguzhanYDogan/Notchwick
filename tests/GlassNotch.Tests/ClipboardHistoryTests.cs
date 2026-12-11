using GlassNotch.Core.Clipboard;

namespace GlassNotch.Tests;

public class ClipboardHistoryTests
{
    private static ClipItem Text(string t, DateTime? at = null) =>
        new(Guid.NewGuid(), ClipKind.Text, t, null, at ?? DateTime.Now, false);

    [Fact]
    public void Add_PutsNewestFirst()
    {
        var h = new ClipboardHistory(10);
        h.Add(Text("a")); h.Add(Text("b"));
        Assert.Equal(["b", "a"], h.Items.Select(i => i.Text));
    }

    [Fact]
    public void Add_SameText_MovesToTopWithoutDuplicate()
    {
        var h = new ClipboardHistory(10);
        h.Add(Text("a")); h.Add(Text("b")); h.Add(Text("a"));
        Assert.Equal(["a", "b"], h.Items.Select(i => i.Text));
    }

    [Fact]
    public void Add_SameText_KeepsPinnedFlag()
    {
        var h = new ClipboardHistory(10);
        var a = h.Add(Text("a"));
        h.TogglePin(a.Id);
        h.Add(Text("a"));
        Assert.True(Assert.Single(h.Items).Pinned);
    }

    [Fact]
    public void Add_OverLimit_EvictsOldestUnpinned()
    {
        var h = new ClipboardHistory(3);
        foreach (var t in new[] { "1", "2", "3", "4" }) h.Add(Text(t));
        Assert.Equal(["4", "3", "2"], h.Items.Select(i => i.Text));
    }

    [Fact]
    public void Lowering_limit_trims_oldest_unpinned_and_notifies()
    {
        var h = new ClipboardHistory(10);
        var a = h.Add(Text("a")); h.TogglePin(a.Id);
        foreach (var t in new[] { "1", "2", "3" }) h.Add(Text(t));
        var changed = 0;
        h.Changed += () => changed++;

        h.Limit = 2;

        Assert.Equal(["a", "3", "2"], h.Items.Select(i => i.Text));
        Assert.Equal(1, changed);
    }

    [Fact]
    public void Add_OverLimit_KeepsPinned()
    {
        var h = new ClipboardHistory(2);
        var a = h.Add(Text("a")); h.TogglePin(a.Id);
        var b = h.Add(Text("b")); h.TogglePin(b.Id);
        h.Add(Text("c"));
        Assert.Equal(3, h.Items.Count);
        Assert.Contains(h.Items, i => i.Text == "a");
        Assert.Contains(h.Items, i => i.Text == "b");
    }

    [Fact]
    public void Items_PinnedFirst()
    {
        var h = new ClipboardHistory(10);
        var a = h.Add(Text("a")); h.Add(Text("b"));
        h.TogglePin(a.Id);
        Assert.Equal(["a", "b"], h.Items.Select(i => i.Text));
    }

    [Fact]
    public void Remove_DeletesItem()
    {
        var h = new ClipboardHistory(10);
        var a = h.Add(Text("a"));
        h.Remove(a.Id);
        Assert.Empty(h.Items);
    }

    [Fact]
    public void Search_IsCaseInsensitiveTurkish()
    {
        var h = new ClipboardHistory(10);
        h.Add(Text("İstanbul trafiği")); h.Add(Text("Ankara"));
        Assert.Equal("İstanbul trafiği", Assert.Single(h.Search("istanbul")).Text);
    }

    [Fact]
    public void Search_Empty_ReturnsAll()
    {
        var h = new ClipboardHistory(10);
        h.Add(Text("a")); h.Add(Text("b"));
        Assert.Equal(2, h.Search("  ").Count());
    }

    [Fact]
    public void EvictingImage_RaisesImageEvicted()
    {
        var h = new ClipboardHistory(1);
        string? evicted = null;
        h.ImageEvicted += f => evicted = f;
        h.Add(new ClipItem(Guid.NewGuid(), ClipKind.Image, null, "img1.png", DateTime.Now, false));
        h.Add(Text("x"));
        Assert.Equal("img1.png", evicted);
    }

    [Fact]
    public void RemovingImage_RaisesImageEvicted()
    {
        var h = new ClipboardHistory(5);
        string? evicted = null;
        h.ImageEvicted += f => evicted = f;
        var img = h.Add(new ClipItem(Guid.NewGuid(), ClipKind.Image, null, "img2.png", DateTime.Now, false));
        h.Remove(img.Id);
        Assert.Equal("img2.png", evicted);
    }

    [Fact]
    public void Load_ReplacesItemsAndAppliesLimit()
    {
        var h = new ClipboardHistory(2);
        h.Load([Text("a"), Text("b"), Text("c")]);
        Assert.Equal(2, h.Items.Count);
    }
}
