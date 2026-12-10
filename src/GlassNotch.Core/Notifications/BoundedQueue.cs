namespace GlassNotch.Core.Notifications;

/// <summary>FIFO that keeps at most <c>limit</c> items, dropping the oldest (they stay in the Action Center).</summary>
public sealed class BoundedQueue<T>(int limit)
{
    private readonly Queue<T> _items = new();

    public int Count => _items.Count;

    public void Enqueue(T item)
    {
        _items.Enqueue(item);
        while (_items.Count > limit) _items.Dequeue();
    }

    public bool TryDequeue(out T item) => _items.TryDequeue(out item!);

    public void Clear() => _items.Clear();
}
