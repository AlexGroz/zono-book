using Zono.Domain.Common;

namespace Zono.Domain.Ordering;

/// <summary>
/// Позиция заказа. Неизменяемая: любое изменение количества - это новая позиция.
/// </summary>
public sealed record OrderLine
{
    public OrderLine(string sku, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainException("Order line requires a SKU.");
        }

        if (quantity <= 0)
        {
            throw new DomainException($"Order line quantity must be positive, but was {quantity}.");
        }

        Sku = sku.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice ?? throw new DomainException("Order line requires a unit price.");
    }

    public string Sku { get; }

    public int Quantity { get; }

    public Money UnitPrice { get; }

    public Money Total => UnitPrice.Multiply(Quantity);
}
