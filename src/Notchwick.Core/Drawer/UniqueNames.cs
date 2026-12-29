namespace Notchwick.Core.Drawer;

public static class UniqueNames
{
    /// <summary>Files from different folders can share a name; inside one archive the later ones become "ad (2).txt".</summary>
    public static IReadOnlyList<string> For(IEnumerable<string> names)
    {
        var all = names.ToArray();
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var originals = new HashSet<string>(all, StringComparer.OrdinalIgnoreCase);
        var result = new string[all.Length];
        for (var i = 0; i < all.Length; i++)
        {
            var name = all[i];
            var n = 1;
            while (!taken.Add(name))
            {
                do name = $"{Path.GetFileNameWithoutExtension(all[i])} ({++n}){Path.GetExtension(all[i])}";
                while (originals.Contains(name));
            }
            result[i] = name;
        }
        return result;
    }
}
