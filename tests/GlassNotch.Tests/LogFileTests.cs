using GlassNotch.Core.Diagnostics;
using Xunit;

namespace GlassNotch.Tests;

public class LogFileTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gn-log-" + Guid.NewGuid().ToString("N"));
    private string Log => Path.Combine(_dir, "log.txt");
    private string Old => Path.Combine(_dir, "log.old.txt");

    public LogFileTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void Appends_while_under_the_limit()
    {
        LogFile.Append(Log, "a\n", maxBytes: 100);
        LogFile.Append(Log, "b\n", maxBytes: 100);
        Assert.Equal("a\nb\n", File.ReadAllText(Log));
        Assert.False(File.Exists(Old));
    }

    [Fact]
    public void Past_the_limit_the_log_becomes_the_old_one_and_a_new_one_starts()
    {
        File.WriteAllText(Log, new string('x', 100));
        LogFile.Append(Log, "new\n", maxBytes: 100);
        Assert.Equal("new\n", File.ReadAllText(Log));
        Assert.Equal(new string('x', 100), File.ReadAllText(Old));
    }

    [Fact]
    public void Only_one_old_log_is_kept()
    {
        File.WriteAllText(Old, "oldest");
        File.WriteAllText(Log, new string('y', 100));
        LogFile.Append(Log, "new\n", maxBytes: 100);
        Assert.Equal(new string('y', 100), File.ReadAllText(Old));
        Assert.Equal(2, Directory.GetFiles(_dir).Length);
    }

    [Fact]
    public void Creates_the_folder_and_file_when_missing()
    {
        var path = Path.Combine(_dir, "sub", "log.txt");
        LogFile.Append(path, "first\n", maxBytes: 100);
        Assert.Equal("first\n", File.ReadAllText(path));
    }

    [Fact]
    public void Default_limit_is_one_megabyte() => Assert.Equal(1024 * 1024, LogFile.DefaultMaxBytes);
}
