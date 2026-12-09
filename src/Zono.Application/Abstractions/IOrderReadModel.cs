using Zono.Application.Orders;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Application.Abstractions;

/// <summary>
/// Порт читающей модели (сторона запросов в CQRS). Запись и чтение разделены:
/// список заказов не должен поднимать весь агрегат с позициями из БД.
///
/// С главы 4 проекция обновляется асинхронно воркером из очереди, поэтому принимает
/// неизменяемый снимок, а не живой агрегат.
/// </summary>
public interface IOrderReadModel
{
    void Upsert(OrderSnapshot snapshot);

    Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken);
}
