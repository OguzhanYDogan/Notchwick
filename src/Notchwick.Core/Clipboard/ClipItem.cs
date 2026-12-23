using System.Text.Json.Serialization;

namespace Notchwick.Core.Clipboard;

public enum ClipKind { Text, Image }

/// <summary>
/// One clipboard history entry. Images live on disk; <see cref="ImageFile"/> is the file name only.
/// An entry with a <see cref="Label"/> is hidden: the label is shown instead of its text.
/// </summary>
public record ClipItem(Guid Id, ClipKind Kind, string? Text, string? ImageFile, DateTime CopiedAt, bool Pinned, string? Label = null)
{
    [JsonIgnore] public bool Hidden => Label != null;

    /// <summary>Without the text: it may be a password.</summary>
    public override string ToString() => $"ClipItem {Id} {Kind}";
}
