using Zono.Domain.Ordering;

namespace Zono.Application.Orders;

/// <summary>Строка входящего запроса на создание заказа (валидируется на входе).</summary>
public sealed record CreateOrderLine(string Sku, int Quantity, decimal UnitPrice);

/// <summary>
/// Команда создания заказа. В главе 9 она станет IRequest&lt;OrderDto&gt; для MediatR -
/// форма данных и смысл при этом не изменятся.
/// </summary>
public sealed record CreateOrderCommand(string CustomerId, string Currency, IReadOnlyList<CreateOrderLine> Lines);

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice, decimal Total);

/// <summary>
/// Выходная модель use case. Это не агрегат: наружу нельзя отдавать объект,
/// через который клиент может менять состояние.
/// </summary>
public sealed record OrderDto(
    OrderId Id,
    string CustomerId,
    OrderStatus Status,
    string Currency,
    decimal Total,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version,
    IReadOnlyList<OrderLineDto> Lines);
