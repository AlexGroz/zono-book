using Zono.Application.Abstractions;
using Zono.Application.Common;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>
/// Сценарии работы с заказом. Пока это один сервис с методами; в главе 9 мы разрежем его
/// на команды и запросы (CQRS) за фасадом MediatR, сохранив поведение.
/// Каждый метод принимает CancellationToken и пробрасывает его в порты.
/// </summary>
public sealed class OrderService
{
    private const int MaxPageSize = 200;

    private readonly IOrderRepository _orders;
    private readonly IOrderReadModel _readModel;
    private readonly IOrderProjectionQueue _projectionQueue;
    private readonly IClock _clock;

    public OrderService(
        IOrderRepository orders,
        IOrderReadModel readModel,
        IOrderProjectionQueue projectionQueue,
        IClock clock)
    {
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        _readModel = readModel ?? throw new ArgumentNullException(nameof(readModel));
        _projectionQueue = projectionQueue ?? throw new ArgumentNullException(nameof(projectionQueue));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<OrderDto> CreateAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var lines = new OrderLine[command.Lines.Count];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = command.Lines[i];
            lines[i] = new OrderLine(line.Sku, line.Quantity, new Money(line.UnitPrice, command.Currency));
        }

        var order = Order.Create(command.CustomerId, command.Currency, lines, _clock.UtcNow);

        await _orders.AddAsync(order, cancellationToken).ConfigureAwait(false);

        // Проекция обновляется асинхронно воркером: сюда кладём неизменяемый снимок.
        // В главе 15 эта же идея превратится в outbox + Kafka.
        await _projectionQueue.EnqueueAsync(OrderSnapshot.From(order), cancellationToken).ConfigureAwait(false);

        return OrderMapper.ToDto(order);
    }

    public async Task<OrderDto> GetAsync(OrderId orderId, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(orderId, cancellationToken).ConfigureAwait(false);
        return OrderMapper.ToDto(order);
    }

    public Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken) =>
        _readModel.GetByStatusAsync(status, NormalizeLimit(limit), cancellationToken);

    public Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken) =>
        _readModel.GetLatestAsync(NormalizeLimit(limit), cancellationToken);

    public async Task<OrderDto> ConfirmAsync(OrderId orderId, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(orderId, cancellationToken).ConfigureAwait(false);

        order.Confirm(_clock.UtcNow);

        await _orders.SaveAsync(order, cancellationToken).ConfigureAwait(false);
        await _projectionQueue.EnqueueAsync(OrderSnapshot.From(order), cancellationToken).ConfigureAwait(false);

        return OrderMapper.ToDto(order);
    }

    public async Task<OrderDto> CancelAsync(OrderId orderId, string reason, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(orderId, cancellationToken).ConfigureAwait(false);

        order.Cancel(reason, _clock.UtcNow);

        await _orders.SaveAsync(order, cancellationToken).ConfigureAwait(false);
        await _projectionQueue.EnqueueAsync(OrderSnapshot.From(order), cancellationToken).ConfigureAwait(false);

        return OrderMapper.ToDto(order);
    }

    private async Task<Order> LoadAsync(OrderId orderId, CancellationToken cancellationToken)
    {
        var order = await _orders.FindAsync(orderId, cancellationToken).ConfigureAwait(false);
        return order ?? throw new OrderNotFoundException(orderId);
    }

    /// <summary>Защита от запроса "дай мне миллион строк": ограничение живёт на границе use case.</summary>
    private static int NormalizeLimit(int limit) => Math.Clamp(limit, 1, MaxPageSize);
}
