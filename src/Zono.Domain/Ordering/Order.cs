namespace Zono.Domain.Ordering;

/// <summary>
/// Агрегат заказа. TODO (глава 1): инварианты, переходы статусов, версия агрегата.
/// Все методы изменения состояния пока бросают NotImplementedException.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = new();

    public OrderId Id { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public string Currency { get; private set; } = string.Empty;

    public OrderStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public int Version { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public Money Total =>
        throw new NotImplementedException("Глава 1: Order.Total");

    public static Order Create(
        string customerId,
        string currency,
        IEnumerable<OrderLine> lines,
        DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.Create");

    public void AddLine(OrderLine line, DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.AddLine");

    public void Confirm(DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.Confirm");

    public void MarkPaid(DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.MarkPaid");

    public void Ship(DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.Ship");

    public void Deliver(DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.Deliver");

    public void Cancel(string reason, DateTimeOffset now) =>
        throw new NotImplementedException("Глава 1: Order.Cancel");
}
