using GlassNotch.Core.Notifications;
using Xunit;

namespace GlassNotch.Tests;

public class BoundedQueueTests
{
    [Fact]
    public void Keeps_arrival_order()
    {
        var q = new BoundedQueue<int>(10);
        q.Enqueue(1); q.Enqueue(2);
        Assert.True(q.TryDequeue(out var a)); Assert.True(q.TryDequeue(out var b));
        Assert.Equal((1, 2), (a, b));
        Assert.False(q.TryDequeue(out _));
    }

    [Fact]
    public void Drops_the_oldest_past_the_limit_and_counts_it()
    {
        var q = new BoundedQueue<int>(2);
        q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
        Assert.Equal(2, q.Count);
        Assert.True(q.TryDequeue(out var first));
        Assert.Equal(2, first);
    }
}
