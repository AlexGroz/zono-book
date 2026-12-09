namespace Zono.Core.Concurrency;

/// <summary>
/// Монотонная последовательность. TODO (глава 5): Interlocked.Increment и Volatile.Read.
/// </summary>
public sealed class SequenceGenerator
{
    public SequenceGenerator(long start = 0)
    {
    }

    public long Current =>
        throw new NotImplementedException("Глава 5: SequenceGenerator.Current");

    public long Next() =>
        throw new NotImplementedException("Глава 5: SequenceGenerator.Next");

    public long Reset(long value) =>
        throw new NotImplementedException("Глава 5: SequenceGenerator.Reset");
}
