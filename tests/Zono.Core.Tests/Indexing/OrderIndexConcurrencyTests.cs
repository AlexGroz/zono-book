using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Indexing;

/// <summary>
/// Глава 4: lock-free чтение под нагрузкой. Тест не доказывает отсутствие всех гонок
/// (это делает дизайн + ревью), но ловит потерю обновлений и падения на согласованности снимков.
/// </summary>
public sealed class OrderIndexConcurrencyTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static OrderSnapshot Snapshot(int index) => OrderSnapshot.From(Order.Create(
        "cust-1",
        "RUB",
        new[] { new OrderLine("SKU-1", 1, new Money(10m, "RUB")) },
        T0.AddMilliseconds(index)));

    [Fact]
    public async Task Parallel_writers_and_readers_keep_the_index_consistent()
    {
        const int writers = 4;
        const int perWriter = 500;
        const int total = writers * perWriter;

        var snapshots = new OrderSnapshot[total];
        for (var i = 0; i < total; i++)
        {
            snapshots[i] = Snapshot(i);
        }

        var index = new OrderIndex();
        using var stop = new CancellationTokenSource();

        var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                // ВАЖНО: каждый вызов читает свой снимок. Нельзя строить инварианты
                // "между" двумя вызовами - между ними писатель уже мог опубликовать новый снимок.
                var pending = index.ByStatus(OrderStatus.Pending);
                foreach (var snapshot in pending)
                {
                    Assert.Equal(OrderStatus.Pending, snapshot.Status);
                }

                var latest = index.Latest(10);
                Assert.True(latest.Count <= 10);
                foreach (var snapshot in latest)
                {
                    Assert.Equal(OrderStatus.Pending, snapshot.Status);
                    Assert.Equal(1, snapshot.LineCount);
                }
            }
        })).ToArray();

        Parallel.For(0, writers, writer =>
        {
            for (var i = 0; i < perWriter; i++)
            {
                index.Upsert(snapshots[(writer * perWriter) + i]);
            }
        });

        await stop.CancelAsync();
        await Task.WhenAll(readers);

        Assert.Equal(total, index.Count);
        Assert.Equal(total, index.ByStatus(OrderStatus.Pending).Count);
    }

    [Fact]
    public async Task Readers_see_only_fully_published_snapshots()
    {
        var index = new OrderIndex();
        var id = OrderId.New();

        // Публикуем снимки, у которых поля жёстко связаны: total = version * 10, lineCount = version.
        // Если бы публикация была неатомарной, читатель увидел бы смесь полей разных версий.
        OrderSnapshot Make(int version) => new(
            id,
            "cust-1",
            OrderStatus.Pending,
            "RUB",
            version * 10m,
            T0,
            T0,
            version,
            version);

        index.Upsert(Make(1));

        var writer = Task.Run(() =>
        {
            for (var version = 2; version <= 500; version++)
            {
                index.Upsert(Make(version));
            }
        });

        while (!writer.IsCompleted)
        {
            Assert.True(index.TryGet(id, out var snapshot));
            Assert.Equal(snapshot.Version * 10m, snapshot.Total);
            Assert.Equal(snapshot.Version, snapshot.LineCount);
        }

        await writer;

        Assert.True(index.TryGet(id, out var final));
        Assert.Equal(500, final.Version);
    }
}
