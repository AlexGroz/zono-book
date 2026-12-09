using Zono.Application.Abstractions;
using Zono.Application.Common;
using Zono.Application.Orders;
using Zono.Domain.Common;
using Zono.Domain.Ordering;
using Zono.Infrastructure.Persistence.InMemory;
using Zono.Infrastructure.ReadModels;

namespace Zono.Application.Tests.Orders;

public sealed class OrderServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private static OrderService CreateService(out InMemoryOrderRepository repository)
    {
        repository = new InMemoryOrderRepository();
        return new OrderService(repository, new InMemoryOrderReadModel(), new FixedClock(Now));
    }

    private static CreateOrderCommand OneLineCommand() => new(
        "customer-1",
        "RUB",
        new[] { new CreateOrderLine("SKU-1", 3, 19.99m) });

    [Fact]
    public async Task Create_persists_order_and_returns_dto()
    {
        var service = CreateService(out var repository);

        var dto = await service.CreateAsync(OneLineCommand(), CancellationToken.None);

        Assert.Equal(59.97m, dto.Total);
        Assert.Equal(OrderStatus.Pending, dto.Status);

        var stored = await repository.FindAsync(dto.Id, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(dto.Id, stored!.Id);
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
        var service = CreateService(out _);
        var created = await service.CreateAsync(OneLineCommand(), CancellationToken.None);

        var confirmed = await service.ConfirmAsync(created.Id, CancellationToken.None);

        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
        Assert.Equal(created.Version + 1, confirmed.Version);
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
}
