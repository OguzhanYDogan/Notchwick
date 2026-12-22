using System.Security.Cryptography;

namespace Notchwick.Core.Clipboard;

/// <summary>
/// Files only this Windows account can read (DPAPI). A short mark at the start tells them apart from the plain
/// files older versions wrote.
/// </summary>
public static class ProtectedFile
{
    private static readonly byte[] Mark = "NWP1"u8.ToArray();

    public static void Write(string path, byte[] content)
    {
        byte[] bytes = [.. Mark, .. ProtectedData.Protect(content, null, DataProtectionScope.CurrentUser)];
        var tmp = path + ".tmp";
        File.WriteAllBytes(tmp, bytes);
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>Reads a protected or a plain file. Throws CryptographicException if it cannot be decrypted.</summary>
    public static byte[] Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return bytes.AsSpan().StartsWith(Mark)
            ? ProtectedData.Unprotect(bytes[Mark.Length..], null, DataProtectionScope.CurrentUser)
            : bytes;
    }

    /// <summary>Protects a plain file in place; leaves it as it is if that fails.</summary>
    public static void Upgrade(string path)
    {
        try
        {
            if (!IsProtected(path)) Write(path, File.ReadAllBytes(path));
        }
        catch (Exception e) when (e is CryptographicException or IOException or UnauthorizedAccessException) { }
    }

    private static bool IsProtected(string path)
    {
        using var file = File.OpenRead(path);
        var head = new byte[Mark.Length];
        return file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) == head.Length && head.AsSpan().SequenceEqual(Mark);
    }
}
