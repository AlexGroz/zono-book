namespace Zono.Domain.Ordering;

/// <summary>
/// Идентификатор заказа. TODO (главы 1 и 3): Parse/TryParse/TryFormat/ToString.
/// New() работает, чтобы можно было создавать заказы при отладке.
/// </summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.NewGuid());

    public static OrderId Parse(string value) =>
        throw new NotImplementedException("Глава 1: OrderId.Parse");

    public static bool TryParse(ReadOnlySpan<char> value, out OrderId orderId) =>
        throw new NotImplementedException("Глава 3: OrderId.TryParse");

    public bool TryFormat(Span<char> destination, out int charsWritten) =>
        throw new NotImplementedException("Глава 3: OrderId.TryFormat");

    public override string ToString() =>
        throw new NotImplementedException("Глава 1: OrderId.ToString");
}
