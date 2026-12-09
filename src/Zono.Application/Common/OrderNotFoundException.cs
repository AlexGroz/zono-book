using Zono.Domain.Ordering;

namespace Zono.Application.Common;

/// <summary>Заказ не найден. На границе API превращается в 404.</summary>
public sealed class OrderNotFoundException : Exception
{
    public OrderNotFoundException(OrderId orderId)
        : base($"Order {orderId} was not found.")
    {
        OrderId = orderId;
    }

    public OrderId OrderId { get; }
}
