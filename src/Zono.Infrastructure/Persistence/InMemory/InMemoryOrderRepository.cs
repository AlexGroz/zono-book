using System.Collections.Concurrent;
using Zono.Application.Abstractions;
using Zono.Domain.Ordering;

namespace Zono.Infrastructure.Persistence.InMemory;

/// <summary>
/// Первая (намеренно простая) реализация порта. Потокобезопасна на уровне словаря,
/// но хранит ссылки на агрегаты: это допустимо для walking skeleton и тестов,
/// пока нет БД. В главе 4 читающая модель станет отдельной и неизменяемой,
/// а в главе 7 появится настоящий PostgreSQL-репозиторий на Dapper.
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<OrderId, Order> _orders = new();

    public Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_orders.TryAdd(order.Id, order))
        {
            throw new InvalidOperationException($"Order {order.Id} already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _orders.TryGetValue(orderId, out var order);
        return Task.FromResult(order);
    }

    public Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_orders.ContainsKey(order.Id))
        {
            throw new InvalidOperationException($"Order {order.Id} does not exist and cannot be saved.");
        }

        _orders[order.Id] = order;
        return Task.CompletedTask;
    }
}
