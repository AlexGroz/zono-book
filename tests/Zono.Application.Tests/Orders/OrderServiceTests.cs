using Zono.Application.Abstractions;
using Zono.Application.Common;
using Zono.Application.Orders;
using Zono.Core.Indexing;
using Zono.Domain.Common;
using Zono.Domain.Ordering;
using Zono.Infrastructure.Persistence.InMemory;
using Zono.Infrastructure.Queues;
using Zono.Infrastructure.ReadModels;

namespace Zono.Application.Tests.Orders;

public sealed class OrderServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private static OrderService CreateService(
        out InMemoryOrderRepository repository,
        out InMemoryOrderProjectionQueue queue,
        out InMemoryOrderReadModel readModel)
    {
        repository = new InMemoryOrderRepository();
        readModel = new InMemoryOrderReadModel();
        queue = new InMemoryOrderProjectionQueue(capacity: 64);
        return new OrderService(repository, readModel, queue, new FixedClock(Now));
    }

    private static OrderService CreateService(out InMemoryOrderRepository repository)
    {
        return CreateService(out repository, out _, out _);
    }

    /// <summary>Ручной "воркер": перекладывает очередь в проекцию, чтобы проверить согласованность.</summary>
    private static void DrainProjection(InMemoryOrderProjectionQueue queue, InMemoryOrderReadModel readModel)
    {
        while (queue.TryRead(out var snapshot))
        {
            readModel.Upsert(snapshot);
        }
    }

    private static CreateOrderCommand OneLineCommand() => new(
        "customer-1",
        "RUB",
        new[] { new CreateOrderLine("SKU-1", 3, 19.99m) });

    [Fact]
    public async Task Create_persists_order_and_enqueues_projection()
    {
        var service = CreateService(out var repository, out var queue, out _);

        var dto = await service.CreateAsync(OneLineCommand(), CancellationToken.None);

        Assert.Equal(59.97m, dto.Total);
        Assert.Equal(OrderStatus.Pending, dto.Status);

        var stored = await repository.FindAsync(dto.Id, CancellationToken.None);
        Assert.NotNull(stored);

        Assert.True(queue.TryRead(out var snapshot));
        Assert.Equal(dto.Id, snapshot.Id);
        Assert.Equal(OrderStatus.Pending, snapshot.Status);
        Assert.Equal(59.97m, snapshot.Total);
    }

    [Fact]
    public async Task Projection_becomes_readable_after_the_worker_drains_the_queue()
    {
        var service = CreateService(out _, out var queue, out var readModel);
        await service.CreateAsync(OneLineCommand(), CancellationToken.None);

        // Проекция ещё не обновлена: запись асинхронная (eventual consistency).
        Assert.Empty(await service.GetByStatusAsync(OrderStatus.Pending, 10, CancellationToken.None));

        DrainProjection(queue, readModel);

        var items = await service.GetByStatusAsync(OrderStatus.Pending, 10, CancellationToken.None);
        Assert.Single(items);
    }

    [Fact]
    public async Task Get_throws_when_order_does_not_exist()
    {
        var service = CreateService(out _);

        var exception = await Assert.ThrowsAsync<OrderNotFoundException>(
            () => service.GetAsync(OrderId.New(), CancellationToken.None));

        Assert.Contains("was not found", exception.Message);
    }

    [Fact]
    public async Task Confirm_changes_status_and_increments_version()
    {
        var service = CreateService(out _, out var queue, out _);
        var created = await service.CreateAsync(OneLineCommand(), CancellationToken.None);
        queue.TryRead(out _);

        var confirmed = await service.ConfirmAsync(created.Id, CancellationToken.None);

        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
        Assert.Equal(created.Version + 1, confirmed.Version);
        Assert.True(queue.TryRead(out var snapshot));
        Assert.Equal(OrderStatus.Confirmed, snapshot.Status);
    }

    [Fact]
    public async Task Confirm_twice_is_rejected_by_domain()
    {
        var service = CreateService(out _);
        var created = await service.CreateAsync(OneLineCommand(), CancellationToken.None);
        await service.ConfirmAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(
            () => service.ConfirmAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Cancel_requires_reason()
    {
        var service = CreateService(out _);
        var created = await service.CreateAsync(OneLineCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(
            () => service.CancelAsync(created.Id, " ", CancellationToken.None));
    }

    [Fact]
    public async Task Cancellation_token_is_honored_even_by_in_memory_adapter()
    {
        var service = CreateService(out _);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.CreateAsync(OneLineCommand(), cts.Token));
    }

    [Fact]
    public void Snapshot_does_not_capture_later_mutations()
    {
        var order = Order.Create("customer-1", "RUB", new[] { new OrderLine("SKU-1", 1, new Money(10m, "RUB")) }, Now);
        var snapshot = OrderSnapshot.From(order);

        order.Confirm(Now.AddMinutes(1));

        Assert.Equal(OrderStatus.Pending, snapshot.Status);
    }
}
