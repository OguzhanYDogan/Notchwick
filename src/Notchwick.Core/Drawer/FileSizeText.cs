using System.Globalization;

namespace Notchwick.Core.Drawer;

public static class FileSizeText
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] Units = ["KB", "MB", "GB", "TB"];

    /// <summary>"300 KB", "4,2 MB": a decimal only below ten, where it still says something.</summary>
    public static string Format(long bytes)
    {
        var value = Math.Max(0, bytes) / 1024.0;
        if (bytes is > 0 and < 1024) value = 1;
        var unit = 0;
        while (Math.Round(value) >= 1024 && unit < Units.Length - 1) { value /= 1024; unit++; }
        return value.ToString(unit > 0 && Math.Round(value, 1) < 10 ? "0.#" : "0", Turkish) + " " + Units[unit];
    }
}
