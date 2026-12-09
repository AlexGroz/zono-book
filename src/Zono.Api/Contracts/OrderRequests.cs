using Zono.Application.Orders;

namespace Zono.Api.Contracts;

/// <summary>
/// HTTP-контракт специально отделён от команды Application:
/// API можно менять (переименовать поле, добавить версию), не ломая сценарии.
/// </summary>
public sealed record CreateOrderRequest(
    string CustomerId,
    string Currency,
    IReadOnlyList<CreateOrderLineRequest> Lines)
{
    public CreateOrderCommand ToCommand()
    {
        var lines = new CreateOrderLine[Lines.Count];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = Lines[i];
            lines[i] = new CreateOrderLine(line.Sku, line.Quantity, line.UnitPrice);
        }

        return new CreateOrderCommand(CustomerId, Currency, lines);
    }
}

public sealed record CreateOrderLineRequest(string Sku, int Quantity, decimal UnitPrice);

public sealed record CancelOrderRequest(string Reason);
