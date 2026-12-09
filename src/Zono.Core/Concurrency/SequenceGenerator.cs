namespace Zono.Core.Concurrency;

/// <summary>
/// Монотонная последовательность без блокировок: один атомарный инкремент,
/// никаких lock и никаких "потерянных" значений под конкуренцией.
///
/// Применение: порядковые номера событий, ключи идемпотентности (глава 8),
/// трассировка аудита. Это НЕ распределённый генератор: в кластере из нескольких
/// инстансов последовательности начнут пересекаться - для распределённого случая
/// нужен PostgreSQL sequence или Snowflake-подобный id (обсуждается в главе 17).
/// </summary>
public sealed class SequenceGenerator
{
    private long _value;

    public SequenceGenerator(long start = 0)
    {
        _value = start;
    }

    public long Current => Volatile.Read(ref _value);

    /// <summary>Атомарный инкремент: возвращает уникальное значение для каждого вызова.</summary>
    public long Next() => Interlocked.Increment(ref _value);

    /// <summary>Только для тестов и сценариев восстановления после сбоя.</summary>
    public long Reset(long value) => Interlocked.Exchange(ref _value, value);
}
