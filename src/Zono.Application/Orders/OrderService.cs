using Zono.Application.Abstractions;
using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>
/// Сценарии работы с заказом. TODO (главы 1, 2, 9): создать/прочитать/подтвердить/отменить,
/// списки из читающей модели, публикация снимков в очередь.
/// </summary>
public sealed class OrderService
{
    public OrderService(
        IOrderRepository orders,
        IOrderReadModel readModel,
        IOrderProjectionQueue projectionQueue,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(readModel);
        ArgumentNullException.ThrowIfNull(projectionQueue);
        ArgumentNullException.ThrowIfNull(clock);
    }

    public Task<OrderDto> CreateAsync(CreateOrderCommand command, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: OrderService.CreateAsync");

    public Task<OrderDto> GetAsync(OrderId orderId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: OrderService.GetAsync");

    public Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 2: OrderService.GetByStatusAsync");

    public Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 2: OrderService.GetLatestAsync");

    public Task<OrderDto> ConfirmAsync(OrderId orderId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: OrderService.ConfirmAsync");

    public Task<OrderDto> CancelAsync(OrderId orderId, string reason, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: OrderService.CancelAsync");
}
