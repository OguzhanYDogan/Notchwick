namespace GlassNotch.Core.Clipboard;

public enum ClipKind { Text, Image }

/// <summary>One clipboard history entry. Images live on disk; <see cref="ImageFile"/> is the file name only.</summary>
public record ClipItem(Guid Id, ClipKind Kind, string? Text, string? ImageFile, DateTime CopiedAt, bool Pinned);
