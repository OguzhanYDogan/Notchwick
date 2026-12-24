using Notchwick.Core.Themes;

namespace Notchwick.Tests;

public class WindowsModePlanTests
{
    private const int Dark = 0, Light = 1;

    [Fact]
    public void A_light_theme_on_dark_windows_switches_and_remembers()
        => Assert.Equal(new WindowsModeStep(true, Light, new(Dark, Light)), WindowsModePlan.Follow(true, Dark, null));

    [Fact]
    public void Nothing_to_do_when_windows_already_matches()
        => Assert.Equal(new WindowsModeStep(false, null, null), WindowsModePlan.Follow(false, Dark, null));

    /// <summary>Also the start after a crash: the first original must survive.</summary>
    [Fact]
    public void Following_again_keeps_the_original()
        => Assert.Equal(new WindowsModeStep(false, null, new(Dark, Light)), WindowsModePlan.Follow(true, Light, new(Dark, Light)));

    [Fact]
    public void Back_on_the_original_mode_nothing_is_left_to_restore()
        => Assert.Equal(new WindowsModeStep(true, Dark, null), WindowsModePlan.Follow(false, Light, new(Dark, Light)));

    [Fact]
    public void Restore_puts_the_original_back()
        => Assert.Equal(new WindowsModeStep(true, Dark, null), WindowsModePlan.Restore(Light, new(Dark, Light)));

    [Fact]
    public void Restore_removes_a_value_that_was_not_there()
        => Assert.Equal(new WindowsModeStep(true, null, null), WindowsModePlan.Restore(Light, new(null, Light)));

    [Fact]
    public void Restore_does_nothing_without_a_change()
        => Assert.Equal(new WindowsModeStep(false, null, null), WindowsModePlan.Restore(Dark, null));

    /// <summary>The user picked another mode in Windows meanwhile: theirs stays.</summary>
    [Fact]
    public void A_mode_the_user_chose_meanwhile_is_kept()
    {
        Assert.Equal(new WindowsModeStep(false, null, null), WindowsModePlan.Restore(Dark, new(null, Light)));
        Assert.Equal(new WindowsModeStep(false, null, null), WindowsModePlan.Follow(false, Dark, new(null, Light)));
        Assert.Equal(new WindowsModeStep(true, Light, new(Dark, Light)), WindowsModePlan.Follow(true, Dark, new(null, Light)));
    }
}
