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
        return Guid.TryParse(value, out var guid)
            ? new OrderId(guid)
            : throw new DomainException($"'{value}' is not a valid order id.");
    }

    // "N" - 32 символа без дефисов: компактный, удобный для логов и URL.
    public override string ToString() => Value.ToString("N");
}
