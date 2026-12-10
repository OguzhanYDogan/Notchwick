using System.Globalization;

namespace GlassNotch.Core.Clipboard;

/// <summary>In-memory clipboard history: newest first, pinned items on top and exempt from the limit.</summary>
public class ClipboardHistory(int limit)
{
    private static readonly CompareInfo Turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
    private readonly List<ClipItem> _items = []; // newest first, regardless of pin

    private int _limit = limit;

    /// <summary>Most unpinned entries kept; lowering it drops the oldest at once.</summary>
    public int Limit
    {
        get => _limit;
        set
        {
            if (value == _limit) return;
            _limit = value;
            var before = _items.Count;
            Trim();
            if (_items.Count != before) Changed?.Invoke();
        }
    }

    /// <summary>Raised with the file name when an image entry leaves the history.</summary>
    public event Action<string>? ImageEvicted;

    public event Action? Changed;

    public IReadOnlyList<ClipItem> Items => [.. _items.Where(i => i.Pinned), .. _items.Where(i => !i.Pinned)];

    public void Load(IEnumerable<ClipItem> items)
    {
        _items.Clear();
        _items.AddRange(items.OrderByDescending(i => i.CopiedAt));
        Trim();
        Changed?.Invoke();
    }

    /// <summary>Adds an item; identical text moves the existing entry to the top (keeping its pin).</summary>
    public ClipItem Add(ClipItem item)
    {
        if (item.Kind == ClipKind.Text)
        {
            var existing = _items.FindIndex(i => i.Kind == ClipKind.Text && i.Text == item.Text);
            if (existing >= 0)
            {
                item = item with { Id = _items[existing].Id, Pinned = _items[existing].Pinned };
                _items.RemoveAt(existing);
            }
        }
        _items.Insert(0, item);
        Trim();
        Changed?.Invoke();
        return item;
    }

    public void TogglePin(Guid id)
    {
        var i = _items.FindIndex(x => x.Id == id);
        if (i < 0) return;
        _items[i] = _items[i] with { Pinned = !_items[i].Pinned };
        Trim();
        Changed?.Invoke();
    }

    public void Remove(Guid id)
    {
        var i = _items.FindIndex(x => x.Id == id);
        if (i < 0) return;
        var item = _items[i];
        _items.RemoveAt(i);
        if (item.ImageFile != null) ImageEvicted?.Invoke(item.ImageFile);
        Changed?.Invoke();
    }

    /// <summary>Removes every unpinned entry.</summary>
    public void ClearUnpinned()
    {
        foreach (var item in _items.Where(i => !i.Pinned).ToList()) Remove(item.Id);
    }

    public IEnumerable<ClipItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return Items;
        var q = query.Trim();
        return Items.Where(i => i.Text != null && Turkish.IndexOf(i.Text, q, CompareOptions.IgnoreCase) >= 0);
    }

    private void Trim()
    {
        var unpinned = _items.Count(i => !i.Pinned);
        for (var idx = _items.Count - 1; idx >= 0 && unpinned > Limit; idx--)
        {
            if (_items[idx].Pinned) continue;
            var item = _items[idx];
            _items.RemoveAt(idx);
            unpinned--;
            if (item.ImageFile != null) ImageEvicted?.Invoke(item.ImageFile);
        }
    }
}
