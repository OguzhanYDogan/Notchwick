namespace GlassNotch.Core.Stats;

/// <summary>Fixed-size buffer that keeps the most recent values.</summary>
public class RingBuffer<T>(int capacity)
{
    private readonly T[] _items = new T[capacity];
    private int _start, _count;

    public int Capacity => capacity;

    public void Push(T value)
    {
        if (_count < capacity) { _items[(_start + _count) % capacity] = value; _count++; }
        else { _items[_start] = value; _start = (_start + 1) % capacity; }
    }

    /// <summary>Values from oldest to newest.</summary>
    public IReadOnlyList<T> Snapshot()
    {
        var result = new T[_count];
        for (var i = 0; i < _count; i++) result[i] = _items[(_start + i) % capacity];
        return result;
    }
}
