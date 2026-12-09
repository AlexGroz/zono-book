using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Indexing;

public sealed class OrderIndexTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Order NewOrder(DateTimeOffset createdAt) => Order.Create(
        "cust-1",
        "RUB",
        new[] { new OrderLine("SKU-1", 1, new Money(10m, "RUB")) },
        createdAt);

    [Fact]
    public void Upsert_then_try_get_returns_the_same_instance()
    {
        var index = new OrderIndex();
        var order = NewOrder(T0);

        index.Upsert(order);

        Assert.True(index.TryGet(order.Id, out var found));
        Assert.Same(order, found);
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Try_get_returns_false_for_unknown_id()
    {
        var index = new OrderIndex();

        Assert.False(index.TryGet(OrderId.New(), out var found));
        Assert.Null(found);
    }

    [Fact]
    public void Upsert_moves_order_between_status_buckets()
    {
        var index = new OrderIndex();
        var order = NewOrder(T0);
        index.Upsert(order);

        // Агрегат мутабельный: к моменту повторного Upsert его статус уже Confirmed.
        order.Confirm(T0.AddMinutes(1));
        index.Upsert(order);

        Assert.Empty(index.ByStatus(OrderStatus.Pending));
        Assert.Single(index.ByStatus(OrderStatus.Confirmed));
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Repeated_upsert_without_status_change_does_not_duplicate()
    {
        var index = new OrderIndex();
        var order = NewOrder(T0);

        index.Upsert(order);
        index.Upsert(order);
        index.Upsert(order);

        Assert.Single(index.ByStatus(OrderStatus.Pending));
        Assert.Equal(1, index.Count);
    }

    [Fact]
    public void Latest_returns_newest_first_and_respects_limit()
    {
        var index = new OrderIndex();
        for (var i = 0; i < 50; i++)
        {
            index.Upsert(NewOrder(T0.AddMinutes(i)));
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
        index.Upsert(NewOrder(T0));
        index.Upsert(NewOrder(T0.AddMinutes(1)));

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
        var order = NewOrder(T0);
        index.Upsert(order);

        Assert.True(index.Remove(order.Id));
        Assert.False(index.Remove(order.Id));
        Assert.Equal(0, index.Count);
        Assert.Empty(index.ByStatus(OrderStatus.Pending));
        Assert.False(index.TryGet(order.Id, out _));
    }

    [Fact]
    public void By_status_returns_empty_collection_for_unknown_status()
    {
        var index = new OrderIndex();

        Assert.Empty(index.ByStatus(OrderStatus.Delivered));
    }
}
