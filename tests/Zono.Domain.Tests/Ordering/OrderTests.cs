using Zono.Domain.Common;
using Zono.Domain.Ordering;

namespace Zono.Domain.Tests.Ordering;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private static OrderLine RubLine(string sku, int quantity, decimal price) =>
        new(sku, quantity, new Money(price, "RUB"));

    private static Order CreateOrder() => Order.Create(
        "customer-1",
        "RUB",
        new[]
        {
            RubLine("SKU-1", 2, 100m),
            RubLine("SKU-2", 1, 49.90m),
        },
        Now);

    [Fact]
    public void Create_calculates_total_and_starts_in_pending()
    {
        var order = CreateOrder();

        Assert.Equal(249.90m, order.Total.Amount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(1, order.Version);
        Assert.Equal(Now, order.CreatedAt);
        Assert.Equal(2, order.Lines.Count);
    }

    [Fact]
    public void Create_rejects_empty_composition()
    {
        var exception = Assert.Throws<DomainException>(
            () => Order.Create("customer-1", "RUB", Array.Empty<OrderLine>(), Now));

        Assert.Contains("at least one line", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_rejects_blank_customer_id()
    {
        Assert.Throws<DomainException>(() => Order.Create("  ", "RUB", new[] { RubLine("SKU-1", 1, 10m) }, Now));
    }

    [Fact]
    public void Create_rejects_line_in_another_currency()
    {
        var usdLine = new OrderLine("SKU-1", 1, new Money(10m, "USD"));

        var exception = Assert.Throws<DomainException>(() => Order.Create("customer-1", "RUB", new[] { usdLine }, Now));

        Assert.Contains("USD", exception.Message);
    }

    [Fact]
    public void Confirm_moves_pending_to_confirmed_and_bumps_version()
    {
        var order = CreateOrder();

        order.Confirm(Now);

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(2, order.Version);
    }

    [Fact]
    public void MarkPaid_requires_confirmed_status()
    {
        var order = CreateOrder();

        var exception = Assert.Throws<DomainException>(() => order.MarkPaid(Now));

        Assert.Contains("Confirmed", exception.Message);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void AddLine_is_forbidden_after_confirmation()
    {
        var order = CreateOrder();
        order.Confirm(Now);

        Assert.Throws<DomainException>(() => order.AddLine(RubLine("SKU-3", 1, 5m), Now));
    }

    [Fact]
    public void Cancel_is_forbidden_after_shipping()
    {
        var order = CreateOrder();
        order.Confirm(Now);
        order.MarkPaid(Now);
        order.Ship(Now);

        var exception = Assert.Throws<DomainException>(() => order.Cancel("customer changed mind", Now));

        Assert.Contains("after shipping", exception.Message);
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Cancel_requires_reason()
    {
        var order = CreateOrder();

        Assert.Throws<DomainException>(() => order.Cancel("   ", Now));
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void Happy_path_reaches_delivered()
    {
        var order = CreateOrder();

        order.Confirm(Now);
        order.MarkPaid(Now);
        order.Ship(Now);
        order.Deliver(Now);

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(5, order.Version);
    }
}
