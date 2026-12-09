using GlassNotch.Core.Clipboard;

namespace GlassNotch.Tests;

public class ClipboardStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-clip-" + Guid.NewGuid());

    [Fact]
    public void Store_RoundTrip()
    {
        var store = new ClipboardStore(_dir);
        var item = new ClipItem(Guid.NewGuid(), ClipKind.Text, "merhaba", null, new DateTime(2026, 12, 9, 10, 0, 0), true);
        store.Save([item]);
        Assert.Equal(item, Assert.Single(new ClipboardStore(_dir).Load()));
    }

    [Fact]
    public void Store_Missing_ReturnsEmpty() => Assert.Empty(new ClipboardStore(_dir).Load());

    [Fact]
    public void Store_CorruptJson_ReturnsEmpty()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "clipboard.json"), "[{bozuk");
        Assert.Empty(new ClipboardStore(_dir).Load());
    }

    [Fact]
    public void SaveImage_WritesFileInImageFolder()
    {
        var store = new ClipboardStore(_dir);
        var name = store.SaveImage([1, 2, 3]);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(store.ImagePath(name)));
        Assert.StartsWith(Path.Combine(_dir, "clip-images"), store.ImagePath(name));
    }

    [Fact]
    public void Load_DropsImagesWhoseFileIsMissing()
    {
        var store = new ClipboardStore(_dir);
        store.Save([new ClipItem(Guid.NewGuid(), ClipKind.Image, null, "yok.png", DateTime.Now, false)]);
        Assert.Empty(store.Load());
    }

    [Fact]
    public void DeleteImage_RemovesFile()
    {
        var store = new ClipboardStore(_dir);
        var name = store.SaveImage([9]);
        store.DeleteImage(name);
        Assert.False(File.Exists(store.ImagePath(name)));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
