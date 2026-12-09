using Zono.Domain.Ordering;

namespace Zono.Core.Indexing;

/// <summary>
/// Неизменяемый снимок заказа для читающей модели.
/// Агрегат <see cref="Order"/> мутабельный и живёт под записью, поэтому в индекс и в очередь
/// попадает не он, а копия-значение: читатели видят целостное состояние на момент публикации.
/// </summary>
public readonly record struct OrderSnapshot(
    OrderId Id,
    string CustomerId,
    OrderStatus Status,
    string Currency,
    decimal Total,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version,
    int LineCount)
{
    public static OrderSnapshot From(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return new OrderSnapshot(
            order.Id,
            order.CustomerId,
            order.Status,
            order.Currency,
            order.Total.Amount,
            order.CreatedAt,
            order.UpdatedAt,
            order.Version,
            order.Lines.Count);
    }
}
