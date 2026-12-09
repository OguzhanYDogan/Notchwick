using System.IO;
using System.Text;

namespace GlassNotch.Services;

/// <summary>
/// "GlassNotch.exe --diag &lt;file&gt;": reads (never changes) what each service sees and writes it to a file.
/// Used to verify services on a live machine without touching its settings.
/// </summary>
public static class Diagnostics
{
    private static readonly List<(string Name, Func<string> Read)> Probes = [];

    public static void Register(string name, Func<string> read) => Probes.Add((name, read));

    public static void Write(string path)
    {
        var sb = new StringBuilder();
        foreach (var (name, read) in Probes)
        {
            string value;
            try { value = read(); } catch (Exception e) { value = "ERROR " + e.GetType().Name + ": " + e.Message; }
            sb.AppendLine($"[{name}] {value}");
        }
        File.WriteAllText(path, sb.ToString());
    }
}
