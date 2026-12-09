using Zono.Application.Abstractions;
using Zono.Application.Orders;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Infrastructure.ReadModels;

/// <summary>
/// Проекция на основе <see cref="OrderIndex"/>. Пока пишем в неё синхронно из того же процесса,
/// а сам индекс защищён обычным lock: он не потокобезопасен (глава 2).
/// Глава 4 уберёт этот lock: индекс станет immutable-snapshot, читатели - lock-free,
/// а запись пойдёт через очередь.
/// </summary>
public sealed class InMemoryOrderReadModel : IOrderReadModel
{
    private readonly OrderIndex _index = new();
    private readonly object _gate = new();

    public void Upsert(Order order)
    {
        lock (_gate)
        {
            _index.Upsert(order);
        }
    }

    public Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var orders = _index.ByStatus(status);
            var result = new List<OrderSummary>(Math.Min(orders.Count, limit));
            foreach (var order in orders)
            {
                if (result.Count == limit)
                {
                    break;
                }

                result.Add(ToSummary(order));
            }

            return Task.FromResult<IReadOnlyList<OrderSummary>>(result);
        }
    }

    public Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var orders = _index.Latest(limit);
            var result = new OrderSummary[orders.Count];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = ToSummary(orders[i]);
            }

            return Task.FromResult<IReadOnlyList<OrderSummary>>(result);
        }
    }

    private static OrderSummary ToSummary(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status,
        order.Currency,
        order.Total.Amount,
        order.CreatedAt,
        order.Version);
}
