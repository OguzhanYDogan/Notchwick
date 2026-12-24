using System.Text.RegularExpressions;
using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public class TaskbarTintTests
{
    /// <summary>Windows draws its own light or dark layer on top: a tint only works in the mode it was made for.</summary>
    [Fact]
    public void Every_theme_has_a_tint_in_its_own_windows_mode_only()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            Assert.Matches(new Regex("^#[0-9A-F]{6}$"), TaskbarTint.For(theme, windowsIsLight: theme.IsLight));
            Assert.Null(TaskbarTint.For(theme, windowsIsLight: !theme.IsLight));
        }
    }

    [Theory]
    [InlineData("#2F5FB8", 0xFFB85F2F)]
    [InlineData("#C8323F", 0xFF3F32C8)]
    [InlineData("#000000", 0xFF000000)]
    public void Windows_takes_the_colour_as_opaque_abgr(string hex, uint expected)
        => Assert.Equal(expected, TaskbarTint.ToAbgr(hex));
}
