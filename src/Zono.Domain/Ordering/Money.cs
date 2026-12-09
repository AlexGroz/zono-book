using Zono.Domain.Common;

namespace Zono.Domain.Ordering;

/// <summary>
/// Деньги - value object и, начиная с главы 3, значимый тип (readonly record struct).
/// Причина: деньги создаются на каждый пересчёт суммы и на каждую позицию заказа.
/// Класс давал по объекту в куче на каждую операцию; struct живёт на стеке/в регистрах.
///
/// Ограничение: default(Money) невалиден (Currency == null). Внутри домена деньги
/// создаются только через конструктор или <see cref="Zero"/>, а наружу тип не выходит.
/// </summary>
public readonly record struct Money
{
    private const string Rub = "RUB";
    private const string Usd = "USD";
    private const string Eur = "EUR";

    public Money(decimal amount, string currency)
    {
        if (amount < 0m)
        {
            throw new DomainException("Money amount cannot be negative.");
        }

        Amount = amount;
        Currency = NormalizeCurrency(currency);
    }

    public decimal Amount { get; }

    public string Currency { get; }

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

    /// <summary>
    /// Нормализация без аллокации: возвращаем заранее созданный литерал,
    /// а не результат ToUpperInvariant() (который создавал новую строку на каждый вызов).
    /// </summary>
    private static string NormalizeCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new DomainException("Currency is required.");
        }

        if (currency.Equals(Rub, StringComparison.OrdinalIgnoreCase))
        {
            return Rub;
        }

        if (currency.Equals(Usd, StringComparison.OrdinalIgnoreCase))
        {
            return Usd;
        }

        if (currency.Equals(Eur, StringComparison.OrdinalIgnoreCase))
        {
            return Eur;
        }

        throw new DomainException($"Unsupported currency '{currency}'. Supported: RUB, USD, EUR.");
    }

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new DomainException($"Currency mismatch: {Currency} and {other.Currency}.");
        }
    }
}
