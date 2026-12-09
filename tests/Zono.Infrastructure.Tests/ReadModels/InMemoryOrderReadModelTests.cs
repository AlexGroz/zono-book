using Zono.Core.Indexing;
using Zono.Domain.Ordering;
using Zono.Infrastructure.ReadModels;

namespace Zono.Infrastructure.Tests.ReadModels;

public sealed class InMemoryOrderReadModelTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Order NewOrder(int index, decimal price = 10m) => Order.Create(
        "cust-1",
        "RUB",
        new[] { new OrderLine("SKU-1", 1, new Money(price, "RUB")) },
        T0.AddMinutes(index));

    [Fact]
    public async Task GetByStatus_returns_only_matching_orders()
    {
        var readModel = new InMemoryOrderReadModel();
        var pending = NewOrder(0);
        var confirmed = NewOrder(1);
        confirmed.Confirm(T0);

        readModel.Upsert(OrderSnapshot.From(pending));
        readModel.Upsert(OrderSnapshot.From(confirmed));

        var items = await readModel.GetByStatusAsync(OrderStatus.Confirmed, 10, CancellationToken.None);

        var only = Assert.Single(items);
        Assert.Equal(confirmed.Id, only.Id);
        Assert.Equal(OrderStatus.Confirmed, only.Status);
        Assert.Equal(10m, only.Total);
    }

    [Fact]
    public async Task GetByStatus_respects_limit()
    {
        var readModel = new InMemoryOrderReadModel();
        for (var i = 0; i < 5; i++)
        {
            readModel.Upsert(OrderSnapshot.From(NewOrder(i)));
        }

        var items = await readModel.GetByStatusAsync(OrderStatus.Pending, 2, CancellationToken.None);

        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task GetLatest_returns_newest_first()
    {
        var readModel = new InMemoryOrderReadModel();
        for (var i = 0; i < 20; i++)
        {
            readModel.Upsert(OrderSnapshot.From(NewOrder(i)));
        }

        var items = await readModel.GetLatestAsync(3, CancellationToken.None);

        Assert.Equal(3, items.Count);
        Assert.Equal(T0.AddMinutes(19), items[0].CreatedAt);
        Assert.Equal(T0.AddMinutes(18), items[1].CreatedAt);
        Assert.Equal(T0.AddMinutes(17), items[2].CreatedAt);
    }

    [Fact]
    public async Task Upsert_with_status_change_moves_item_between_buckets()
    {
        var readModel = new InMemoryOrderReadModel();
        var order = NewOrder(0);
        readModel.Upsert(OrderSnapshot.From(order));

        order.Confirm(T0.AddMinutes(1));
        readModel.Upsert(OrderSnapshot.From(order));

        Assert.Empty(await readModel.GetByStatusAsync(OrderStatus.Pending, 10, CancellationToken.None));
        Assert.Single(await readModel.GetByStatusAsync(OrderStatus.Confirmed, 10, CancellationToken.None));
    }

    [Fact]
    public async Task Cancellation_is_honored()
    {
        var readModel = new InMemoryOrderReadModel();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => readModel.GetLatestAsync(10, cts.Token));
    }
}
