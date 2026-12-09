using System.Runtime.InteropServices;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;

namespace Zono.Core.Tests.Concurrency;

public sealed class LockFreePrimitivesTests
{
    [Fact]
    public void Padded_long_occupies_two_cache_lines()
    {
        Assert.Equal(128, Marshal.SizeOf<PaddedLong>());
    }

    [Fact]
    public async Task Sequence_generator_never_returns_duplicates_under_parallel_load()
    {
        const int threads = 8;
        const int perThread = 10_000;
        var generator = new SequenceGenerator();
        var results = new long[threads * perThread];

        await Task.WhenAll(Enumerable.Range(0, threads).Select(worker => Task.Run(() =>
        {
            for (var i = 0; i < perThread; i++)
            {
                results[(worker * perThread) + i] = generator.Next();
            }
        })));

        Assert.Equal(threads * perThread, results.Distinct().Count());
        Assert.Equal(threads * perThread, generator.Current);
        Assert.Equal(1, results.Min());
        Assert.Equal(threads * perThread, results.Max());
    }

    [Fact]
    public void Metrics_counter_increments_without_losses()
    {
        const int threads = 8;
        const int perThread = 10_000;
        var metrics = new MetricsCounter();

        Parallel.For(0, threads, _ =>
        {
            for (var i = 0; i < perThread; i++)
            {
                metrics.IncrementIndexed();
            }
        });

        Assert.Equal(threads * perThread, metrics.Snapshot().Indexed);
        Assert.Equal(0, metrics.Snapshot().Dropped);
    }

    [Fact]
    public void Ring_buffer_rejects_capacity_that_is_not_a_power_of_two()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpscRingBuffer<long>(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpscRingBuffer<long>(0));
    }

    [Fact]
    public void Ring_buffer_is_fifo_and_reports_full_and_empty()
    {
        var buffer = new SpscRingBuffer<int>(4);

        Assert.False(buffer.TryDequeue(out _));

        for (var i = 0; i < 4; i++)
        {
            Assert.True(buffer.TryEnqueue(i));
        }

        Assert.False(buffer.TryEnqueue(4));
        Assert.Equal(4, buffer.Count);

        for (var i = 0; i < 4; i++)
        {
            Assert.True(buffer.TryDequeue(out var value));
            Assert.Equal(i, value);
        }

        Assert.False(buffer.TryDequeue(out _));
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void Ring_buffer_wraps_around_without_breaking_order()
    {
        var buffer = new SpscRingBuffer<int>(4);

        for (var round = 0; round < 10; round++)
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.True(buffer.TryEnqueue((round * 3) + i));
            }

            for (var i = 0; i < 3; i++)
            {
                Assert.True(buffer.TryDequeue(out var value));
                Assert.Equal((round * 3) + i, value);
            }
        }
    }

    [Fact]
    public async Task Single_producer_and_single_consumer_deliver_everything_in_order()
    {
        const int total = 200_000;
        var buffer = new SpscRingBuffer<long>(1024);

        var producer = Task.Run(() =>
        {
            for (var i = 0; i < total; i++)
            {
                while (!buffer.TryEnqueue(i))
                {
                    Thread.SpinWait(8);
                }
            }
        });

        var consumer = Task.Run(() =>
        {
            var expected = 0L;
            while (expected < total)
            {
                if (!buffer.TryDequeue(out var value))
                {
                    Thread.SpinWait(8);
                    continue;
                }

                if (value != expected)
                {
                    throw new InvalidOperationException($"Out of order: expected {expected}, got {value}.");
                }

                expected++;
            }

            return expected;
        });

        await producer;
        var consumed = await consumer;

        Assert.Equal(total, consumed);
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void Enqueue_and_dequeue_allocate_nothing()
    {
        var buffer = new SpscRingBuffer<AuditRecord>(64);
        var record = new AuditRecord(1, default, default, 1, 10m, DateTimeOffset.UnixEpoch);

        buffer.TryEnqueue(record);
        buffer.TryDequeue(out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100_000; i++)
        {
            if (!buffer.TryEnqueue(record) || !buffer.TryDequeue(out _))
            {
                throw new InvalidOperationException("Ring buffer must not be full or empty here.");
            }
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
