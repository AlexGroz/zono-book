using Microsoft.Extensions.Logging.Abstractions;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;
using Zono.Infrastructure.Queues;
using Zono.Infrastructure.ReadModels;
using Zono.Infrastructure.Workers;

namespace Zono.Infrastructure.Tests.Workers;

public sealed class OrderProjectionWorkerTests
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

    private static OrderProjectionWorker CreateWorker(
        InMemoryOrderProjectionQueue queue,
        InMemoryOrderReadModel readModel,
        MetricsCounter metrics,
        SpscRingBuffer<AuditRecord> audit) =>
        new(queue, readModel, metrics, audit, new SequenceGenerator(), NullLogger<OrderProjectionWorker>.Instance);

    [Fact]
    public async Task Worker_projects_every_snapshot_and_stops_without_errors()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 64);
        var readModel = new InMemoryOrderReadModel();
        var metrics = new MetricsCounter();
        var audit = new SpscRingBuffer<AuditRecord>(64);
        var worker = CreateWorker(queue, readModel, metrics, audit);

        await worker.StartAsync(CancellationToken.None);

        for (var i = 0; i < 5; i++)
        {
            await queue.EnqueueAsync(Snapshot(i), CancellationToken.None);
        }

        await WaitUntilAsync(
            async () => (await readModel.GetLatestAsync(10, CancellationToken.None)).Count == 5,
            TimeSpan.FromSeconds(5));

        await worker.StopAsync(CancellationToken.None);
        worker.Dispose();

        var latest = await readModel.GetLatestAsync(10, CancellationToken.None);
        Assert.Equal(5, latest.Count);
        Assert.Equal(5, metrics.Indexed);
        Assert.Equal(0, metrics.Dropped);
        Assert.Equal(5, audit.Count);
    }

    [Fact]
    public async Task Worker_counts_dropped_records_when_audit_buffer_is_full()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 64);
        var readModel = new InMemoryOrderReadModel();
        var metrics = new MetricsCounter();
        var audit = new SpscRingBuffer<AuditRecord>(2); // намеренно крошечный, без consumer
        var worker = CreateWorker(queue, readModel, metrics, audit);

        await worker.StartAsync(CancellationToken.None);

        for (var i = 0; i < 4; i++)
        {
            await queue.EnqueueAsync(Snapshot(i), CancellationToken.None);
        }

        await WaitUntilAsync(() => Task.FromResult(metrics.Indexed == 4), TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);
        worker.Dispose();

        Assert.Equal(2, audit.Count);
        Assert.Equal(2, metrics.Dropped);
    }

    [Fact]
    public async Task Worker_stops_gracefully_when_the_token_is_cancelled()
    {
        var queue = new InMemoryOrderProjectionQueue(capacity: 8);
        var readModel = new InMemoryOrderReadModel();
        var worker = CreateWorker(queue, readModel, new MetricsCounter(), new SpscRingBuffer<AuditRecord>(8));

        using var cts = new CancellationTokenSource();
        await worker.StartAsync(cts.Token);
        await cts.CancelAsync();

        await worker.StopAsync(CancellationToken.None);
        worker.Dispose();

        Assert.Empty(await readModel.GetLatestAsync(10, CancellationToken.None));
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail($"Condition was not met within {timeout}.");
    }
}
