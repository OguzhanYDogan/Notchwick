namespace GlassNotch.Core.Media;

public enum VolumeKey { None, Up, Down, Mute }

/// <summary>
/// The keyboard's volume keys, handled by GlassNotch instead of Windows so the notch can show the level in
/// place of the Windows indicator. Steps of 2 on even levels, like Windows.
/// </summary>
public static class VolumeKeys
{
    public const uint VkMute = 0xAD, VkDown = 0xAE, VkUp = 0xAF;
    private const int Step = 2;

    public static VolumeKey From(uint vk) => vk switch
    {
        VkUp => VolumeKey.Up,
        VkDown => VolumeKey.Down,
        VkMute => VolumeKey.Mute,
        _ => VolumeKey.None,
    };

    /// <summary>New level (0–100) and mute state after a press. Turning it up also unmutes.</summary>
    public static (int Level, bool Muted) Apply(int level, bool muted, VolumeKey key) => key switch
    {
        VolumeKey.Up => (Math.Min(100, level / Step * Step + Step), false),
        VolumeKey.Down => (Math.Max(0, (level + 1) / Step * Step - Step), muted),
        VolumeKey.Mute => (level, !muted),
        _ => (level, muted),
    };

    /// <summary>
    /// Whether to take the keys from Windows: only when the notch can show the level. Off in the settings, over a
    /// full-screen app (the notch hides there) or with no output device, Windows handles them as usual.
    /// </summary>
    public static bool Intercepts(bool enabled, bool fullscreen, bool hasOutput) => enabled && !fullscreen && hasOutput;
}
