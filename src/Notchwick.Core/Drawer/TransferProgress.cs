namespace Notchwick.Core.Drawer;

/// <summary>
/// How much of each file has gone out. Written by the server's connections, read by the screen, so it locks.
/// A file counts as delivered only once its download ended well: a broken one starts again from nothing.
/// </summary>
public sealed class TransferProgress
{
    private readonly object _gate = new();
    private readonly long[] _sizes, _sent;
    private readonly bool[] _delivered;
    private readonly List<int> _order = [];
    private int _active;

    public TransferProgress(IEnumerable<long> sizes)
    {
        _sizes = sizes.Select(s => Math.Max(1, s)).ToArray(); // an empty file still has to be fetched
        _sent = new long[_sizes.Length];
        _delivered = new bool[_sizes.Length];
    }

    public int Count => _sizes.Length;
    /// <summary>Downloads running now.</summary>
    public int Active { get { lock (_gate) return _active; } }
    public bool HasStarted { get { lock (_gate) return _order.Count > 0; } }
    public bool AllDelivered { get { lock (_gate) return _delivered.All(d => d); } }

    /// <summary>Raised on a server thread when a download starts or ends.</summary>
    public event Action? Changed;

    /// <summary>A download of these files begins (all of them for the archive).</summary>
    public void Begin(IReadOnlyList<int> files)
    {
        lock (_gate)
        {
            _active++;
            foreach (var i in files)
            {
                if (!_order.Contains(i)) _order.Add(i);
                if (!_delivered[i]) _sent[i] = 0;
            }
        }
        Changed?.Invoke();
    }

    public void Report(int file, long sent)
    {
        lock (_gate) _sent[file] = Math.Max(_sent[file], Math.Min(sent, _sizes[file]));
    }

    public void End(IReadOnlyList<int> files, bool delivered)
    {
        lock (_gate)
        {
            _active--;
            foreach (var i in files)
            {
                _delivered[i] |= delivered;
                _sent[i] = _delivered[i] ? _sizes[i] : 0;
            }
        }
        Changed?.Invoke();
    }

    /// <summary>Overall share (0–1) and that of each file.</summary>
    public (double Total, double[] Files) Read()
    {
        lock (_gate)
            return ((double)_sent.Sum() / Math.Max(1, _sizes.Sum()), _sent.Select((s, i) => (double)s / _sizes[i]).ToArray());
    }

    /// <summary>The files in the order the phone asked for them, the others behind.</summary>
    public int[] Order()
    {
        lock (_gate) return [.. _order, .. Enumerable.Range(0, _sizes.Length).Where(i => !_order.Contains(i))];
    }
}
