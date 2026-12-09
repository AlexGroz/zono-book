namespace Zono.Application.Orders.Formatting;

/// <summary>
/// CSV из пачки сводок. TODO (глава 3): ArrayPool + построчное форматирование.
/// </summary>
public sealed class OrderSummaryCsvBuilder
{
    public string Build(IReadOnlyList<OrderSummary> items) =>
        throw new NotImplementedException("Глава 3: OrderSummaryCsvBuilder.Build");
}
