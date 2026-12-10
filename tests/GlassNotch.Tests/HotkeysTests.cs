using GlassNotch.Core.Settings;
using Xunit;

namespace GlassNotch.Tests;

public class HotkeysTests
{
    [Fact]
    public void Display_lists_modifiers_in_windows_order()
        => Assert.Equal("Win+Ctrl+Alt+Shift+N",
            new Hotkey(HotkeyAction.ToggleNotch, HotkeyModifiers.Shift | HotkeyModifiers.Alt | HotkeyModifiers.Win | HotkeyModifiers.Control, 'N').Display);

    [Fact]
    public void Defaults_are_win_alt_n_and_u()
    {
        Assert.Equal(["Win+Alt+N", "Win+Alt+U"], Hotkeys.Defaults.Select(h => h.Display));
        Assert.Equal([HotkeyAction.ToggleNotch, HotkeyAction.ToggleMic], Hotkeys.Defaults.Select(h => h.Action));
    }

    [Fact]
    public void Virtual_key_is_the_upper_case_letter()
        => Assert.Equal(0x4Du, new Hotkey(HotkeyAction.ToggleMic, HotkeyModifiers.Win, 'm').VirtualKey);
}
