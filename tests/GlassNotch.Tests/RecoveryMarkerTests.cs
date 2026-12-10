using GlassNotch.Core.Taskbar;
using Xunit;

namespace GlassNotch.Tests;

public class RecoveryMarkerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-marker-" + Guid.NewGuid().ToString("N"));
    private string MarkerPath => Path.Combine(_dir, "sub", "taskbar-hidden.marker");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Set_ThenIsSet()
    {
        var m = new RecoveryMarker(MarkerPath);
        Assert.False(m.IsSet);
        m.Set();
        Assert.True(m.IsSet);
    }

    [Fact]
    public void Clear_RemovesFile()
    {
        var m = new RecoveryMarker(MarkerPath);
        m.Set();
        m.Clear();
        Assert.False(m.IsSet);
        Assert.False(File.Exists(MarkerPath));
    }

    [Fact]
    public void Clear_WhenMissing_DoesNotThrow()
    {
        var m = new RecoveryMarker(MarkerPath);
        m.Clear();
        Assert.False(m.IsSet);
    }

    [Fact]
    public void Set_SurvivesNewInstance()
    {
        new RecoveryMarker(MarkerPath).Set();
        Assert.True(new RecoveryMarker(MarkerPath).IsSet);
    }

    [Fact]
    public void Set_Twice_StaysSet()
    {
        var m = new RecoveryMarker(MarkerPath);
        m.Set();
        m.Set();
        Assert.True(m.IsSet);
    }
}
