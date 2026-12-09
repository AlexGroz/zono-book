using Zono.Application.Orders;
using Zono.Domain.Ordering;

namespace Zono.Application.Abstractions;

/// <summary>
/// Порт читающей модели (сторона запросов в CQRS). Запись и чтение разделены:
/// список заказов не должен поднимать весь агрегат с позициями из БД.
///
/// Сейчас проекция живёт в памяти. В главе 4 запись в неё пойдёт через очередь,
/// в главе 7 появится SQL-проекция с индексами, в главе 15 - outbox + Kafka.
/// </summary>
public interface IOrderReadModel
{
    /// <summary>Обновляет проекцию по изменённому агрегату. Вызывается после успешного сохранения.</summary>
    void Upsert(Order order);

    Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken);
}
