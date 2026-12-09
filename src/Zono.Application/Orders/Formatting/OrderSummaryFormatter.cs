namespace Zono.Application.Orders.Formatting;

/// <summary>
/// Форматирование строки CSV без аллокаций. TODO (глава 3): SpanWriter + TryFormat полей.
/// </summary>
public static class OrderSummaryFormatter
{
    public const int MaxRowLength = 160;

    public static bool TryFormat(OrderSummary summary, Span<char> destination, out int written) =>
        throw new NotImplementedException("Глава 3: OrderSummaryFormatter.TryFormat");
}
