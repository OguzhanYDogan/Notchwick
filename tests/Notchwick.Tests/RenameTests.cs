using Notchwick.Core.Settings;

namespace Notchwick.Tests;

/// <summary>The app was called "GlassNotch" before: its data and sign-in entry carry over once.</summary>
public class DataFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "nw-data-" + Guid.NewGuid().ToString("N"));
    private string Old => Path.Combine(_root, "GlassNotch");
    private string New => Path.Combine(_root, DataFolder.Name);

    public DataFolderTests() => Directory.CreateDirectory(_root);
    public void Dispose() => Directory.Delete(_root, true);

    private void WriteOld()
    {
        Directory.CreateDirectory(Path.Combine(Old, "clip-images"));
        File.WriteAllText(Path.Combine(Old, "settings.json"), "old");
        File.WriteAllText(Path.Combine(Old, "clip-images", "a.png"), "img");
    }

    [Fact]
    public void Old_data_moves_to_the_new_folder()
    {
        WriteOld();
        Assert.Equal(New, DataFolder.Migrate(_root));
        Assert.Equal("old", File.ReadAllText(Path.Combine(New, "settings.json")));
        Assert.True(File.Exists(Path.Combine(New, "clip-images", "a.png")));
        Assert.False(Directory.Exists(Old));
    }

    [Fact]
    public void Existing_new_data_is_never_overwritten()
    {
        WriteOld();
        Directory.CreateDirectory(New);
        File.WriteAllText(Path.Combine(New, "settings.json"), "new");
        Assert.Equal(New, DataFolder.Migrate(_root));
        Assert.Equal("new", File.ReadAllText(Path.Combine(New, "settings.json")));
        Assert.True(Directory.Exists(Old));
    }

    [Fact]
    public void Nothing_to_move_uses_the_new_folder() => Assert.Equal(New, DataFolder.Migrate(_root));

    [Fact]
    public void Data_that_cannot_be_moved_stays_in_use()
    {
        WriteOld();
        using (File.Open(Path.Combine(Old, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Equal(Old, DataFolder.Migrate(_root));
        Assert.Equal(New, DataFolder.Migrate(_root)); // next start
    }

    [Fact]
    public void Locating_moves_nothing()
    {
        WriteOld();
        Assert.Equal(Old, DataFolder.Locate(_root));
        Assert.True(Directory.Exists(Old));
    }
}

public class LegacyStartupTests
{
    [Fact]
    public void An_enabled_old_entry_carries_over() => Assert.True(StartupEntry.CarryOver("\"C:\\App\\GlassNotch.exe\"", null));

    [Fact]
    public void No_old_entry_carries_nothing() => Assert.False(StartupEntry.CarryOver(null, null));

    [Theory]
    [InlineData(2, true)]    // Windows writes an even first byte for enabled
    [InlineData(3, false)]   // and an odd one when it was switched off in Task Manager
    public void An_entry_switched_off_in_Task_Manager_stays_off(byte state, bool expected)
        => Assert.Equal(expected, StartupEntry.CarryOver("\"C:\\App\\GlassNotch.exe\"", [state, 0, 0]));
}
