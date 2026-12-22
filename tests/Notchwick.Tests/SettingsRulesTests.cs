using Notchwick.Core.Settings;
using Xunit;

namespace Notchwick.Tests;

public class SettingsRulesTests
{
    [Fact]
    public void Startup_command_quotes_the_exe_path()
        => Assert.Equal("\"C:\\Program Files\\Notchwick\\Notchwick.exe\"",
            StartupEntry.Command(@"C:\Program Files\Notchwick\Notchwick.exe"));

    [Theory]
    [InlineData("\"C:\\App\\Notchwick.exe\"", true)]
    [InlineData("C:\\App\\Notchwick.exe", true)]
    [InlineData("\"c:\\app\\notchwick.exe\"", true)]
    [InlineData("\"C:\\Other\\Notchwick.exe\"", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Startup_entry_matches_only_this_exe(string? value, bool expected)
        => Assert.Equal(expected, StartupEntry.PointsTo(value, @"C:\App\Notchwick.exe"));

    [Theory]
    [InlineData(10, SettingsRules.ClipboardLimitMin)]
    [InlineData(5000, SettingsRules.ClipboardLimitMax)]
    [InlineData(260, 250)]
    [InlineData(275, 300)]
    [InlineData(200, 200)]
    public void Clipboard_limit_is_clamped_and_snapped_to_steps(int value, int expected)
        => Assert.Equal(expected, SettingsRules.ClipboardLimit(value));
}
