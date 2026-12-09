using Zono.Domain.Common;
using Zono.Domain.Ordering;

namespace Zono.Domain.Tests.Ordering;

public sealed class MoneyTests
{
    [Fact]
    public void Constructor_normalizes_currency_to_upper_case()
    {
        var money = new Money(10.5m, "rub");

        Assert.Equal("RUB", money.Currency);
        Assert.Equal(10.5m, money.Amount);
    }

    [Fact]
    public void Constructor_rejects_negative_amount()
    {
        var exception = Assert.Throws<DomainException>(() => new Money(-0.01m, "RUB"));

        Assert.Contains("negative", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("RU")]
    [InlineData("ROUBLE")]
    public void Constructor_rejects_invalid_currency_code(string currency)
    {
        Assert.Throws<DomainException>(() => new Money(1m, currency));
    }

    [Fact]
    public void Add_rejects_currency_mismatch()
    {
        var rub = new Money(100m, "RUB");
        var usd = new Money(1m, "USD");

        Assert.Throws<DomainException>(() => rub.Add(usd));
    }

    [Fact]
    public void Add_sums_amounts_of_the_same_currency()
    {
        var result = new Money(100m, "RUB").Add(new Money(23.45m, "RUB"));

        Assert.Equal(123.45m, result.Amount);
        Assert.Equal("RUB", result.Currency);
    }

    [Fact]
    public void Multiply_scales_amount()
    {
        Assert.Equal(59.97m, new Money(19.99m, "RUB").Multiply(3).Amount);
    }

    [Fact]
    public void Value_objects_with_same_values_are_equal()
    {
        Assert.Equal(new Money(5m, "RUB"), new Money(5.00m, "rub"));
        Assert.NotEqual(new Money(5m, "RUB"), new Money(5m, "USD"));
    }
}
