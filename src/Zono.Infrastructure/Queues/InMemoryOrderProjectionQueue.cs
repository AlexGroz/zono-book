using Zono.Application.Abstractions;
using Zono.Core.Indexing;

namespace Zono.Infrastructure.Queues;

/// <summary>
/// Очередь проекции. TODO (глава 4): Channel с BoundedChannelFullMode.Wait,
/// SingleReader, ReadAllAsync, TryRead, Complete.
/// </summary>
public sealed class InMemoryOrderProjectionQueue : IOrderProjectionQueue
{
    public const int DefaultCapacity = 1024;

    public InMemoryOrderProjectionQueue(int capacity = DefaultCapacity)
    {
        Capacity = capacity;
    }

    public int Capacity { get; }

    public int Count =>
        throw new NotImplementedException("Глава 4: InMemoryOrderProjectionQueue.Count");

    public ValueTask EnqueueAsync(OrderSnapshot snapshot, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 4: InMemoryOrderProjectionQueue.EnqueueAsync");

    public IAsyncEnumerable<OrderSnapshot> ReadAllAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 4: InMemoryOrderProjectionQueue.ReadAllAsync");

    public bool TryRead(out OrderSnapshot snapshot) =>
        throw new NotImplementedException("Глава 4: InMemoryOrderProjectionQueue.TryRead");

    public bool Complete() =>
        throw new NotImplementedException("Глава 4: InMemoryOrderProjectionQueue.Complete");
}
