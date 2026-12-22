namespace GlassNotch.Core.Meetings;

/// <summary>
/// The microphone button in a Teams call window. Its id is the same in every language, but the state shows only
/// in its label, which names what a click would do ("Unmute mic" means you are muted now).
/// </summary>
public static class TeamsMicButton
{
    public const string AutomationId = "microphone-button";

    /// <summary>Muted or not; null when the label is missing or in a language other than Turkish or English.</summary>
    public static bool? IsMuted(string? label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        if (Has("sesini aç") || Has("unmute")) return true;
        if (Has("sessize al") || Has("mute")) return false;
        return null;

        bool Has(string text) => label.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
