using System.Buffers;

namespace Zono.Application.Orders.Formatting;

/// <summary>
/// CSV из пачки сводок: буфер арендуется в ArrayPool и возвращается обратно,
/// поэтому на 10 000 строк мы получаем одну аллокацию - саму итоговую строку.
/// </summary>
public sealed class OrderSummaryCsvBuilder
{
    private const string Header = "id,customer,status,total,createdAt\n";

    public string Build(IReadOnlyList<OrderSummary> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var capacity = Math.Max(Header.Length + (items.Count * OrderSummaryFormatter.MaxRowLength), 256);
        var buffer = ArrayPool<char>.Shared.Rent(capacity);

        try
        {
            int written;
            while (!TryBuild(items, buffer, out written))
            {
                // Редкий случай: строка оказалась длиннее запаса - удваиваем буфер.
                ArrayPool<char>.Shared.Return(buffer);
                capacity *= 2;
                buffer = ArrayPool<char>.Shared.Rent(capacity);
            }

            return new string(buffer, 0, written);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    private static bool TryBuild(IReadOnlyList<OrderSummary> items, Span<char> buffer, out int written)
    {
        written = 0;

        if (!Header.TryCopyTo(buffer))
        {
            return false;
        }

        written = Header.Length;

        foreach (var item in items)
        {
            if (!OrderSummaryFormatter.TryFormat(item, buffer[written..], out var rowWritten))
            {
                return false;
            }

            written += rowWritten;
        }

        return true;
    }
}
