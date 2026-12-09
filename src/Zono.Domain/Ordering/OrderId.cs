using Zono.Domain.Common;

namespace Zono.Domain.Ordering;

/// <summary>
/// Идентификатор заказа. Отдельный тип вместо "голого" Guid:
/// компилятор не даст перепутать его с идентификатором клиента или товара.
/// </summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.NewGuid());

    public static OrderId Parse(string value)
    {
        return TryParse(value, out var orderId)
            ? orderId
            : throw new DomainException($"'{value}' is not a valid order id.");
    }

    /// <summary>
    /// Разбор без промежуточной строки и без исключений: принимает и "N" (32 hex),
    /// и канонический Guid с дефисами. Используется на границе HTTP и в парсерах.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> value, out OrderId orderId)
    {
        if (Guid.TryParse(value, out var guid))
        {
            orderId = new OrderId(guid);
            return true;
        }

        orderId = default;
        return false;
    }

    /// <summary>Запись в готовый буфер: 32 символа в формате "N", ноль аллокаций.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten) =>
        Value.TryFormat(destination, out charsWritten, "N");

    // "N" - 32 символа без дефисов: компактный, удобный для логов и URL.
    public override string ToString() => Value.ToString("N");
}
