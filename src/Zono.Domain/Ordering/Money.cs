namespace Zono.Domain.Ordering;

/// <summary>
/// Деньги. TODO (главы 1 и 3): валидация суммы, нормализация валюты, арифметика.
/// Сейчас конструктор только сохраняет значения — инварианты не проверяются.
/// </summary>
public readonly record struct Money
{
    public Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    public static Money Zero(string currency) =>
        throw new NotImplementedException("Глава 1: Money.Zero");

    public Money Add(Money other) =>
        throw new NotImplementedException("Глава 1: Money.Add");

    public Money Multiply(int factor) =>
        throw new NotImplementedException("Глава 1: Money.Multiply");
}
