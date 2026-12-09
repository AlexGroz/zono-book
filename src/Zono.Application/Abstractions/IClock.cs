namespace Zono.Application.Abstractions;

/// <summary>
/// Время как зависимость. Никогда не вызываем DateTimeOffset.UtcNow внутри домена или use case:
/// иначе бизнес-правила и тесты становятся недетерминированными.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
