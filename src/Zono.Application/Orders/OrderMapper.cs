using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>
/// Превращение агрегата в DTO. Один цикл вместо LINQ - чтобы не плодить
/// промежуточные итераторы и замыкания (подробный разбор - в главе 3).
/// </summary>
internal static class OrderMapper
{
    public static OrderDto ToDto(Order order)
    {
        var lines = new OrderLineDto[order.Lines.Count];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = order.Lines[i];
            lines[i] = new OrderLineDto(line.Sku, line.Quantity, line.UnitPrice.Amount, line.Total.Amount);
        }

        return new OrderDto(
            order.Id,
            order.CustomerId,
            order.Status,
            order.Currency,
            order.Total.Amount,
            order.CreatedAt,
            order.UpdatedAt,
            order.Version,
            lines);
    }
}
