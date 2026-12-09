using Zono.Domain.Common;

namespace Zono.Domain.Ordering;

/// <summary>
/// Агрегат Order - единственная точка входа для изменения заказа.
/// Все инварианты (непустой состав, корректные переходы статусов, валюта) проверяются здесь,
/// поэтому сценарии в слое Application не могут перевести заказ в недопустимое состояние.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines;
    private Money _total;

    private Order(OrderId id, string customerId, string currency, List<OrderLine> lines, DateTimeOffset now)
    {
        Id = id;
        CustomerId = customerId;
        Currency = currency;
        _lines = lines;
        Status = OrderStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
        Version = 1;
        _total = CalculateTotal();
    }

    public OrderId Id { get; }

    public string CustomerId { get; }

    public string Currency { get; }

    public OrderStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Версия агрегата: растёт на каждом изменении. Понадобится для оптимистичной
    /// блокировки в главе 8 (UPDATE ... WHERE version = @expected).
    /// </summary>
    public int Version { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    /// <summary>
    /// Сумма заказа. Считается один раз при изменении состава:
    /// Money теперь struct, поэтому кэш не создаёт объектов, а чтение - O(1).
    /// </summary>
    public Money Total => _total;

    public static Order Create(string customerId, string currency, IEnumerable<OrderLine> lines, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new DomainException("Order requires a customer id.");
        }

        ArgumentNullException.ThrowIfNull(lines);

        var materialized = lines.ToList();
        if (materialized.Count == 0)
        {
            throw new DomainException("Order must contain at least one line.");
        }

        var normalizedCurrency = new Money(0m, currency).Currency;
        foreach (var line in materialized)
        {
            if (!string.Equals(line.UnitPrice.Currency, normalizedCurrency, StringComparison.Ordinal))
            {
                throw new DomainException(
                    $"Order line '{line.Sku}' is priced in {line.UnitPrice.Currency}, but the order currency is {normalizedCurrency}.");
            }
        }

        return new Order(OrderId.New(), customerId.Trim(), normalizedCurrency, materialized, now);
    }

    public void AddLine(OrderLine line, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Status != OrderStatus.Pending)
        {
            throw new DomainException($"Cannot add lines to order {Id} in status {Status}.");
        }

        if (!string.Equals(line.UnitPrice.Currency, Currency, StringComparison.Ordinal))
        {
            throw new DomainException($"Order line currency {line.UnitPrice.Currency} does not match order currency {Currency}.");
        }

        _lines.Add(line);
        _total = CalculateTotal();
        Touch(now);
    }

    public void Confirm(DateTimeOffset now) => Transition(OrderStatus.Pending, OrderStatus.Confirmed, now);

    public void MarkPaid(DateTimeOffset now) => Transition(OrderStatus.Confirmed, OrderStatus.Paid, now);

    public void Ship(DateTimeOffset now) => Transition(OrderStatus.Paid, OrderStatus.Shipped, now);

    public void Deliver(DateTimeOffset now) => Transition(OrderStatus.Shipped, OrderStatus.Delivered, now);

    public void Cancel(string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Cancellation requires a reason.");
        }

        if (Status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            throw new DomainException($"Order {Id} cannot be cancelled after shipping (status {Status}).");
        }

        Transition(Status, OrderStatus.Cancelled, now);
    }

    private void Transition(OrderStatus expected, OrderStatus next, DateTimeOffset now)
    {
        if (Status != expected)
        {
            throw new DomainException(
                $"Order {Id} is in status {Status}, but {next} requires status {expected}.");
        }

        Status = next;
        Touch(now);
    }

    private Money CalculateTotal()
    {
        var total = Money.Zero(Currency);
        foreach (var line in _lines)
        {
            total = total.Add(line.Total);
        }

        return total;
    }

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }
}
