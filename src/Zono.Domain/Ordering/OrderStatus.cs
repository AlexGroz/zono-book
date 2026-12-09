namespace Zono.Domain.Ordering;

/// <summary>
/// Состояния заказа и допустимые переходы описаны в <see cref="Order"/>.
/// Числовые значения фиксированы: они попадут в БД (глава 7) и в контракты API.
/// </summary>
public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Paid = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5,
}
