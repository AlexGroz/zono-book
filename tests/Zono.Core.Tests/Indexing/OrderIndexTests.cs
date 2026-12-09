using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Indexing;

public sealed class OrderIndexTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Order NewOrder(DateTimeOffset createdAt, int quantity = 1) => Order.Create(
        "cust-1",
        "RUB",
        new[] { new OrderLine("SKU-1", quantity, new Money(10m, "RUB")) },
        createdAt);

    private static OrderSnapshot Snapshot(DateTimeOffset createdAt, OrderStatus status = OrderStatus.Pending)
    {
        var order = NewOrder(createdAt);
        if (status != OrderStatus.Pending)
        {
            order.Confirm(createdAt);
        }

        return OrderSnapshot.From(order);
    }

    [Fact]
    public void Upsert_then_try_get_returns_the_snapshot()
    {
        var index = new OrderIndex();
        var snapshot = Snapshot(T0);

        index.Upsert(snapshot);

        Assert.True(index.TryGet(snapshot.Id, out var found));
        Assert.Equal(snapshot, found);
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Try_get_returns_false_for_unknown_id()
    {
        var index = new OrderIndex();

        Assert.False(index.TryGet(OrderId.New(), out var found));
        Assert.Equal(default, found);
    }

    [Fact]
    public void Upsert_moves_order_between_status_buckets()
    {
        var index = new OrderIndex();
        var order = NewOrder(T0);
        index.Upsert(OrderSnapshot.From(order));

        order.Confirm(T0.AddMinutes(1));
        index.Upsert(OrderSnapshot.From(order));

        Assert.Empty(index.ByStatus(OrderStatus.Pending));
        var confirmed = Assert.Single(index.ByStatus(OrderStatus.Confirmed));
        Assert.Equal(order.Id, confirmed.Id);
        Assert.Equal(2, confirmed.Version);
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Repeated_upsert_does_not_duplicate()
    {
        var index = new OrderIndex();
        var snapshot = Snapshot(T0);

        index.Upsert(snapshot);
        index.Upsert(snapshot);
        index.Upsert(snapshot);

        Assert.Single(index.ByStatus(OrderStatus.Pending));
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Latest_returns_newest_first_and_respects_limit()
    {
        var index = new OrderIndex();
        for (var i = 0; i < 50; i++)
        {
            index.Upsert(Snapshot(T0.AddMinutes(i)));
        }

        var latest = index.Latest(5);

        Assert.Equal(5, latest.Count);
        Assert.Equal(T0.AddMinutes(49), latest[0].CreatedAt);
        Assert.Equal(T0.AddMinutes(45), latest[4].CreatedAt);
    }

    [Fact]
    public void Latest_returns_everything_when_limit_exceeds_size()
    {
        var index = new OrderIndex();
        index.Upsert(Snapshot(T0));
        index.Upsert(Snapshot(T0.AddMinutes(1)));

        Assert.Equal(2, index.Latest(10).Count);
    }

    [Fact]
    public void Latest_rejects_non_positive_count()
    {
        var index = new OrderIndex();

        Assert.Throws<ArgumentOutOfRangeException>(() => index.Latest(0));
    }

    [Fact]
    public void Remove_cleans_both_indexes()
    {
        var index = new OrderIndex();
        var snapshot = Snapshot(T0);
        index.Upsert(snapshot);

        Assert.True(index.Remove(snapshot.Id));
        Assert.False(index.Remove(snapshot.Id));
        Assert.Equal(0, index.Count);
        Assert.Empty(index.ByStatus(OrderStatus.Pending));
        Assert.False(index.TryGet(snapshot.Id, out _));
    }

    [Fact]
    public void By_status_returns_empty_collection_for_unknown_status()
    {
        var index = new OrderIndex();

        Assert.Empty(index.ByStatus(OrderStatus.Delivered));
    }

    [Fact]
    public void Snapshot_is_detached_from_the_aggregate()
    {
        var order = NewOrder(T0);
        var snapshot = OrderSnapshot.From(order);

        order.Confirm(T0.AddMinutes(1));

        // Старый снимок не изменился: он по-прежнему описывает состояние до Confirm.
        Assert.Equal(OrderStatus.Pending, snapshot.Status);
        Assert.Equal(1, snapshot.Version);

        var fresh = OrderSnapshot.From(order);
        Assert.Equal(OrderStatus.Confirmed, fresh.Status);
        Assert.Equal(2, fresh.Version);
    }
}
