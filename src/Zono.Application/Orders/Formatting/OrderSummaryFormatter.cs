using Zono.Core.Memory;
using Zono.Domain.Ordering;

namespace Zono.Application.Orders.Formatting;

/// <summary>
/// Форматирование строки CSV без единой аллокации: id,customer,status,total,createdAt.
/// Ни интерполяции, ни ToString(), ни StringBuilder - только Span&lt;char&gt;.
/// Такой код уместен на горячем пути (экспорт, логи, метрики), но не в обычных DTO.
/// </summary>
public static class OrderSummaryFormatter
{
    /// <summary>Максимальная длина одной строки при текущих форматах (с запасом).</summary>
    public const int MaxRowLength = 160;

    public static bool TryFormat(OrderSummary summary, Span<char> destination, out int written)
    {
        var writer = new SpanWriter(destination);

        if (!writer.TryWrite(summary.Id)
            || !writer.TryWrite(',')
            || !writer.TryWrite(summary.CustomerId)
            || !writer.TryWrite(',')
            || !writer.TryWrite(StatusName(summary.Status))
            || !writer.TryWrite(',')
            || !writer.TryWrite(summary.Total, "0.00")
            || !writer.TryWrite(',')
            || !writer.TryWrite(summary.CreatedAt)
            || !writer.TryWrite('\n'))
        {
            written = 0;
            return false;
        }

        written = writer.Written;
        return true;
    }

    /// <summary>
    /// Имя статуса без Enum.ToString() (который к тому же лезет в рефлексию/кэш).
    /// Строковые литералы лежат в куче один раз - здесь только ссылки.
    /// </summary>
    private static ReadOnlySpan<char> StatusName(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Pending",
        OrderStatus.Confirmed => "Confirmed",
        OrderStatus.Paid => "Paid",
        OrderStatus.Shipped => "Shipped",
        OrderStatus.Delivered => "Delivered",
        OrderStatus.Cancelled => "Cancelled",
        _ => "Unknown",
    };
}
