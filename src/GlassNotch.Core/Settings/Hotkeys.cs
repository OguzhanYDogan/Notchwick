namespace GlassNotch.Core.Settings;

public enum HotkeyAction { ToggleNotch, ToggleMic }

/// <summary>Same bit values as RegisterHotKey's MOD_* flags.</summary>
[Flags]
public enum HotkeyModifiers : uint { None = 0, Alt = 0x1, Control = 0x2, Shift = 0x4, Win = 0x8 }

public sealed record Hotkey(HotkeyAction Action, HotkeyModifiers Modifiers, char Key)
{
    public uint VirtualKey => char.ToUpperInvariant(Key);

    public string Display
    {
        get
        {
            var parts = new List<string>();
            if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
            if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
            if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
            if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
            parts.Add(char.ToUpperInvariant(Key).ToString());
            return string.Join("+", parts);
        }
    }
}

public static class Hotkeys
{
    public static IReadOnlyList<Hotkey> Defaults { get; } =
    [
        new(HotkeyAction.ToggleNotch, HotkeyModifiers.Win | HotkeyModifiers.Alt, 'N'),
        new(HotkeyAction.ToggleMic, HotkeyModifiers.Win | HotkeyModifiers.Alt, 'U'),
    ];
}
