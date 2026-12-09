using Zono.Core.Concurrency;

namespace Zono.Core.Diagnostics;

/// <summary>
/// Счётчики горячего пути. Инкремент - одна атомарная операция, без lock.
/// Каждый счётчик лежит в своём 128-байтном слоте, чтобы ядра не инвалидировали
/// кэш друг друга (false sharing).
/// </summary>
public sealed class MetricsCounter
{
    private PaddedLong _indexed;
    private PaddedLong _dropped;
    private PaddedLong _flushed;

    public long Indexed => Interlocked.Read(ref _indexed.Value);

    public long Dropped => Interlocked.Read(ref _dropped.Value);

    public long Flushed => Interlocked.Read(ref _flushed.Value);

    public void IncrementIndexed() => Interlocked.Increment(ref _indexed.Value);

    public void IncrementDropped() => Interlocked.Increment(ref _dropped.Value);

    public void AddFlushed(int count)
    {
        if (count > 0)
        {
            Interlocked.Add(ref _flushed.Value, count);
        }
    }

    public MetricsSnapshot Snapshot() => new(Indexed, Dropped, Flushed);
}

/// <summary>Согласованный (по моментам чтения) снимок счётчиков для диагностики.</summary>
public readonly record struct MetricsSnapshot(long Indexed, long Dropped, long Flushed);
