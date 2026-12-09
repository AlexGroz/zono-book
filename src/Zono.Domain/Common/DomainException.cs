namespace Zono.Domain.Common;

/// <summary>
/// Нарушение бизнес-правила (инварианта) модели.
/// Это не "ошибка программы": такое исключение ожидаемо и превращается в 4xx на границе API.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
