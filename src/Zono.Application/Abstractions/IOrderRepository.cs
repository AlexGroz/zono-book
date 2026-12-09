using Zono.Domain.Ordering;

namespace Zono.Application.Abstractions;

/// <summary>
/// Порт хранения агрегата. Слой Application не знает ни про PostgreSQL, ни про Dapper.
/// Реализация "в памяти" живёт в Infrastructure и будет заменена на БД в главе 7.
/// </summary>
public interface IOrderRepository
{
    /// <summary>Добавляет новый заказ. Для существующего Id - ошибка (защита от двойной вставки).</summary>
    Task AddAsync(Order order, CancellationToken cancellationToken);

    Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken);

    /// <summary>Сохраняет изменения существующего заказа.</summary>
    Task SaveAsync(Order order, CancellationToken cancellationToken);
}
