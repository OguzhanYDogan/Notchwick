using Notchwick.Core.Clipboard;

namespace Notchwick.Tests;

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
        Assert.Equal([1, 2, 3], store.ReadImage(name));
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

    private static ClipItem Text(string text) => new(Guid.NewGuid(), ClipKind.Text, text, null, new DateTime(2026, 12, 9), true);
    private string JsonPath => Path.Combine(_dir, "clipboard.json");

    [Fact]
    public void Save_DoesNotLeaveTheTextReadableOnDisk()
    {
        new ClipboardStore(_dir).Save([Text("gizli-metin")]);
        Assert.DoesNotContain("gizli-metin", System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(JsonPath)));
    }

    [Fact]
    public void SaveImage_DoesNotLeaveTheImageReadableOnDisk()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4, 5, 6, 7, 8];
        var store = new ClipboardStore(_dir);
        var onDisk = File.ReadAllBytes(store.ImagePath(store.SaveImage(png)));
        Assert.Equal(-1, onDisk.AsSpan().IndexOf(png));
    }

    [Fact]
    public void Load_EncryptsAHistoryFromAnOlderVersion()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "clip-images"));
        var text = Text("eski-metin");
        var image = new ClipItem(Guid.NewGuid(), ClipKind.Image, null, "eski.png", new DateTime(2026, 12, 9), false);
        File.WriteAllText(JsonPath, System.Text.Json.JsonSerializer.Serialize(new[] { text, image }));
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 9, 8, 7];
        File.WriteAllBytes(Path.Combine(_dir, "clip-images", "eski.png"), png);

        var store = new ClipboardStore(_dir);

        Assert.Equal([text, image], store.Load());
        Assert.Equal(png, store.ReadImage("eski.png"));
        Assert.DoesNotContain("eski-metin", System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(JsonPath)));
        Assert.NotEqual(png, File.ReadAllBytes(store.ImagePath("eski.png")));
        Assert.Equal([text, image], new ClipboardStore(_dir).Load()); // and still there at the next start
    }

    /// <summary>E.g. a file copied from another account: it must not be overwritten by the next save.</summary>
    [Fact]
    public void Load_KeepsAnUndecryptableHistoryAside()
    {
        var store = new ClipboardStore(_dir);
        store.Save([Text("a")]);
        var bytes = File.ReadAllBytes(JsonPath);
        bytes[^1] ^= 0xFF;
        File.WriteAllBytes(JsonPath, bytes);

        Assert.Empty(store.Load());
        store.Save([Text("b")]);

        Assert.Equal(bytes, File.ReadAllBytes(JsonPath + ".unreadable"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
