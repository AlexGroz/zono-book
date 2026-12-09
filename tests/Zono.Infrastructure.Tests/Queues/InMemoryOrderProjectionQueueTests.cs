using System.Threading.Channels;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;
using Zono.Infrastructure.Queues;

namespace Zono.Infrastructure.Tests.Queues;

public sealed class InMemoryOrderProjectionQueueTests
{
    private static OrderSnapshot Snapshot(int index) => new(
        OrderId.New(),
        "cust-1",
        OrderStatus.Pending,
        "RUB",
        10m,
        DateTimeOffset.UnixEpoch.AddSeconds(index),
        DateTimeOffset.UnixEpoch.AddSeconds(index),
        1,
        1);

    [Fact]
    public async Task Reads_items_in_fifo_order()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 8);
        for (var i = 0; i < 3; i++)
        {
            await queue.EnqueueAsync(Snapshot(i), CancellationToken.None);
        }

        var read = new List<OrderSnapshot>();
        await foreach (var snapshot in queue.ReadAllAsync(CancellationToken.None))
        {
            read.Add(snapshot);
            if (read.Count == 3)
            {
                break;
            }
        }

        Assert.Equal(3, read.Count);
        Assert.True(read[0].CreatedAt < read[1].CreatedAt);
        Assert.True(read[1].CreatedAt < read[2].CreatedAt);
    }

    [Fact]
    public async Task Writer_waits_when_the_queue_is_full()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 1);
        await queue.EnqueueAsync(Snapshot(0), CancellationToken.None);

        var secondWrite = queue.EnqueueAsync(Snapshot(1), CancellationToken.None).AsTask();
        await Task.Delay(100);

        Assert.False(secondWrite.IsCompleted, "запись должна ждать, пока в очереди не появится место");

        Assert.True(queue.TryRead(out _));
        await secondWrite.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(queue.TryRead(out var second));
        Assert.Equal(10m, second.Total);
        Assert.Equal(1, second.LineCount);
    }

    [Fact]
    public async Task Cancellation_releases_a_waiting_writer()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 1);
        await queue.EnqueueAsync(Snapshot(0), CancellationToken.None);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => queue.EnqueueAsync(Snapshot(1), cts.Token).AsTask());
    }

    [Fact]
    public async Task Completing_the_queue_lets_the_reader_finish_the_remainder()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 4);
        await queue.EnqueueAsync(Snapshot(0), CancellationToken.None);
        await queue.EnqueueAsync(Snapshot(1), CancellationToken.None);

        Assert.True(queue.Complete());

        var read = new List<OrderSnapshot>();
        await foreach (var snapshot in queue.ReadAllAsync(CancellationToken.None))
        {
            read.Add(snapshot);
        }

        Assert.Equal(2, read.Count);
        await Assert.ThrowsAnyAsync<ChannelClosedException>(
            () => queue.EnqueueAsync(Snapshot(2), CancellationToken.None).AsTask());
    }
}
