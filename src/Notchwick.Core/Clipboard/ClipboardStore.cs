using System.Security.Cryptography;
using System.Text.Json;

namespace Notchwick.Core.Clipboard;

/// <summary>
/// Persists history as clipboard.json plus one file per image in clip-images\. All of them are encrypted for the
/// current Windows account (see <see cref="ProtectedFile"/>).
/// </summary>
public class ClipboardStore(string folder)
{
    private string JsonPath => Path.Combine(folder, "clipboard.json");
    private string ImageFolder => Path.Combine(folder, "clip-images");

    public string ImagePath(string fileName) => Path.Combine(ImageFolder, Path.GetFileName(fileName));

    public List<ClipItem> Load()
    {
        try
        {
            if (!File.Exists(JsonPath)) return [];
            UpgradePlainFiles();
            var items = JsonSerializer.Deserialize<List<ClipItem>>(ProtectedFile.Read(JsonPath)) ?? [];
            return items.Where(i => i.Kind == ClipKind.Text ? i.Text != null : i.ImageFile != null && File.Exists(ImagePath(i.ImageFile))).ToList();
        }
        catch (CryptographicException)
        {
            SetAside(); // the next save must not destroy it
            return [];
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public void Save(IEnumerable<ClipItem> items)
    {
        Directory.CreateDirectory(folder);
        ProtectedFile.Write(JsonPath, JsonSerializer.SerializeToUtf8Bytes(items.ToList()));
    }

    /// <summary>Writes PNG bytes to a new file and returns its name.</summary>
    public string SaveImage(byte[] png)
    {
        Directory.CreateDirectory(ImageFolder);
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.png"[..32] + ".png";
        ProtectedFile.Write(ImagePath(name), png);
        return name;
    }

    /// <summary>The PNG bytes of an image written by <see cref="SaveImage"/>.</summary>
    public byte[] ReadImage(string fileName) => ProtectedFile.Read(ImagePath(fileName));

    public void DeleteImage(string fileName)
    {
        try { File.Delete(ImagePath(fileName)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>Versions before 1.0 stored the history unencrypted.</summary>
    private void UpgradePlainFiles()
    {
        ProtectedFile.Upgrade(JsonPath);
        if (!Directory.Exists(ImageFolder)) return;
        foreach (var image in Directory.GetFiles(ImageFolder, "*.png")) ProtectedFile.Upgrade(image);
    }

    private void SetAside()
    {
        try { File.Move(JsonPath, JsonPath + ".unreadable", overwrite: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
