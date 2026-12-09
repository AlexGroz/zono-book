using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>
/// Элемент читающей модели: только то, что нужно списку, без позиций и служебных полей.
/// С главы 3 это readonly record struct: список из десятков тысяч элементов - это один
/// непрерывный массив значений, а не лес объектов в куче.
/// </summary>
public readonly record struct OrderSummary(
    OrderId Id,
    string CustomerId,
    OrderStatus Status,
    string Currency,
    decimal Total,
    DateTimeOffset CreatedAt,
    int Version);
