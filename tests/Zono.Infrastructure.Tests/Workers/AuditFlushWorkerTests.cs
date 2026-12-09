using Microsoft.Extensions.Logging.Abstractions;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;
using Zono.Domain.Ordering;
using Zono.Infrastructure.Workers;

namespace Zono.Infrastructure.Tests.Workers;

public sealed class AuditFlushWorkerTests
{
    private sealed class RecordingSink : IAuditSink
    {
        private readonly List<AuditRecord> _records = new();

        public IReadOnlyList<AuditRecord> Records
        {
            get
            {
                lock (_records)
                {
                    return _records.ToArray();
                }
            }
        }

        public void Write(IReadOnlyList<AuditRecord> batch)
        {
            lock (_records)
            {
                _records.AddRange(batch);
            }
        }
    }

    private static AuditRecord Record(long sequence) => new(
        sequence,
        OrderId.New(),
        OrderStatus.Pending,
        1,
        10m,
        DateTimeOffset.UnixEpoch.AddSeconds(sequence));

    [Fact]
    public async Task Worker_flushes_buffered_records_in_batches()
    {
        var buffer = new SpscRingBuffer<AuditRecord>(16);
        var sink = new RecordingSink();
        var metrics = new MetricsCounter();
        var worker = new AuditFlushWorker(buffer, sink, metrics, NullLogger<AuditFlushWorker>.Instance);

        for (var i = 1; i <= 3; i++)
        {
            Assert.True(buffer.TryEnqueue(Record(i)));
        }

        await worker.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => sink.Records.Count == 3, TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);
        worker.Dispose();

        Assert.Equal(new long[] { 1, 2, 3 }, sink.Records.Select(r => r.Sequence).ToArray());
        Assert.Equal(3, metrics.Flushed);
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public async Task Worker_drains_remaining_records_on_shutdown()
    {
        var buffer = new SpscRingBuffer<AuditRecord>(16);
        var sink = new RecordingSink();
        var metrics = new MetricsCounter();
        var worker = new AuditFlushWorker(buffer, sink, metrics, NullLogger<AuditFlushWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);

        // Пока воркер спит, кладём записи - они должны быть выгреблены в finally.
        Assert.True(buffer.TryEnqueue(Record(1)));
        Assert.True(buffer.TryEnqueue(Record(2)));

        await worker.StopAsync(CancellationToken.None);
        worker.Dispose();

        Assert.Equal(2, sink.Records.Count);
        Assert.Equal(2, metrics.Flushed);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(20);
        }

        Assert.Fail($"Condition was not met within {timeout}.");
    }
}
