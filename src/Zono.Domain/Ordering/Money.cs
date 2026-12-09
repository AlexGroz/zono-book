using Zono.Domain.Common;

namespace Zono.Domain.Ordering;

/// <summary>
/// Деньги - value object: сумма и валюта неизменяемы, сравниваются по значению.
/// Складывать рубли с долларами нельзя - это ловит конструктор/методы.
/// </summary>
public sealed record Money
{
    public decimal Amount { get; }

    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0m)
        {
            throw new DomainException("Money amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new DomainException($"Currency must be a 3-letter code, but was '{currency}'.");
        }

        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }

    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int factor)
    {
        if (factor < 0)
        {
            throw new DomainException("Money cannot be multiplied by a negative factor.");
        }

        return new Money(Amount * factor, Currency);
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new DomainException($"Currency mismatch: {Currency} and {other.Currency}.");
        }
    }
}
