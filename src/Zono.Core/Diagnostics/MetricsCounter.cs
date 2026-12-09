namespace Zono.Core.Diagnostics;

/// <summary>
/// Счётчики горячего пути. TODO (глава 5): Interlocked + паддинг против false sharing.
/// </summary>
public sealed class MetricsCounter
{
    public long Indexed =>
        throw new NotImplementedException("Глава 5: MetricsCounter.Indexed");

    public long Dropped =>
        throw new NotImplementedException("Глава 5: MetricsCounter.Dropped");

    public long Flushed =>
        throw new NotImplementedException("Глава 5: MetricsCounter.Flushed");

    public void IncrementIndexed() =>
        throw new NotImplementedException("Глава 5: MetricsCounter.IncrementIndexed");

    public void IncrementDropped() =>
        throw new NotImplementedException("Глава 5: MetricsCounter.IncrementDropped");

    public void AddFlushed(int count) =>
        throw new NotImplementedException("Глава 5: MetricsCounter.AddFlushed");

    public MetricsSnapshot Snapshot() =>
        throw new NotImplementedException("Глава 5: MetricsCounter.Snapshot");
}

/// <summary>Снимок счётчиков для диагностики.</summary>
public readonly record struct MetricsSnapshot(long Indexed, long Dropped, long Flushed);
