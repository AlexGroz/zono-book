namespace Zono.Domain.Ordering;

/// <summary>
/// Позиция заказа. TODO (главы 1 и 3): проверки SKU/количества, расчёт суммы, readonly struct.
/// </summary>
public sealed record OrderLine
{
    public OrderLine(string sku, int quantity, Money unitPrice)
    {
        Sku = sku;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public string Sku { get; }

    public int Quantity { get; }

    public Money UnitPrice { get; }

    public Money Total =>
        throw new NotImplementedException("Глава 1: OrderLine.Total");
}
