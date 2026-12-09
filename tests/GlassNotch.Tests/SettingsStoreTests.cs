using GlassNotch.Core.Settings;

namespace GlassNotch.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-tests-" + Guid.NewGuid());
    private string PathIn(string name) => System.IO.Path.Combine(_dir, name);

    [Fact]
    public void Settings_MissingFile_ReturnsDefaults() =>
        Assert.Equal(200, new SettingsStore(PathIn("missing.json")).Load().ClipboardLimit);

    [Fact]
    public void Settings_CorruptFile_ReturnsDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(PathIn("s.json"), "{bozuk");
        Assert.True(new SettingsStore(PathIn("s.json")).Load().TaskbarEnabled);
    }

    [Fact]
    public void Settings_RoundTrip_CreatesFolder()
    {
        var store = new SettingsStore(PathIn("sub/s.json"));
        var s = store.Load();
        s.TaskbarHeight = 64;
        store.Save(s);
        Assert.Equal(64, store.Load().TaskbarHeight);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
