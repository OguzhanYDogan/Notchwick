using System.Text.Json;

namespace GlassNotch.Core.Clipboard;

/// <summary>Persists history as clipboard.json plus PNG files in clip-images\.</summary>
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
            var items = JsonSerializer.Deserialize<List<ClipItem>>(File.ReadAllText(JsonPath)) ?? [];
            return items.Where(i => i.Kind == ClipKind.Text ? i.Text != null : i.ImageFile != null && File.Exists(ImagePath(i.ImageFile))).ToList();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public void Save(IEnumerable<ClipItem> items)
    {
        Directory.CreateDirectory(folder);
        var tmp = JsonPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(items.ToList()));
        File.Move(tmp, JsonPath, overwrite: true);
    }

    /// <summary>Writes PNG bytes to a new file and returns its name.</summary>
    public string SaveImage(byte[] png)
    {
        Directory.CreateDirectory(ImageFolder);
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.png"[..32] + ".png";
        File.WriteAllBytes(ImagePath(name), png);
        return name;
    }

    public void DeleteImage(string fileName)
    {
        try { File.Delete(ImagePath(fileName)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
