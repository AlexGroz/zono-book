using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>
/// Элемент читающей модели: только то, что нужно списку, без позиций и служебных полей.
/// В главе 3 превратится в readonly struct - список из тысяч элементов не должен
/// превращаться в тысячи объектов в куче.
/// </summary>
public sealed record OrderSummary(
    OrderId Id,
    string CustomerId,
    OrderStatus Status,
    string Currency,
    decimal Total,
    DateTimeOffset CreatedAt,
    int Version);
