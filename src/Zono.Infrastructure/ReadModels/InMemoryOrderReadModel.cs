using Zono.Application.Abstractions;
using Zono.Application.Orders;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Infrastructure.ReadModels;

/// <summary>
/// Проекция на основе <see cref="OrderIndex"/>.
///
/// С главы 4 здесь больше нет lock: индекс публикует неизменяемые снимки,
/// поэтому чтение не блокируется и всегда видит целостное состояние.
/// Обновляет проекцию только воркер-потребитель очереди (один писатель).
/// </summary>
public sealed class InMemoryOrderReadModel : IOrderReadModel
{
    private readonly OrderIndex _index = new();

    public void Upsert(OrderSnapshot snapshot) => _index.Upsert(snapshot);

    public Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshots = _index.ByStatus(status);
        var take = Math.Min(snapshots.Count, limit);
        var result = new OrderSummary[take];

        for (var i = 0; i < take; i++)
        {
            result[i] = ToSummary(snapshots[i]);
        }

        return Task.FromResult<IReadOnlyList<OrderSummary>>(result);
    }

    public Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshots = _index.Latest(limit);
        var result = new OrderSummary[snapshots.Count];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = ToSummary(snapshots[i]);
        }

        return Task.FromResult<IReadOnlyList<OrderSummary>>(result);
    }

    private static OrderSummary ToSummary(OrderSnapshot snapshot) => new(
        snapshot.Id,
        snapshot.CustomerId,
        snapshot.Status,
        snapshot.Currency,
        snapshot.Total,
        snapshot.CreatedAt,
        snapshot.Version);
}
