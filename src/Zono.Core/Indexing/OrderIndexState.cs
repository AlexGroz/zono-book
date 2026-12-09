using System.Collections.Immutable;
using Zono.Domain.Ordering;

namespace Zono.Core.Indexing;

/// <summary>
/// Неизменяемое состояние индекса. Любая "запись" возвращает новый экземпляр,
/// старый остаётся валидным для читателей, которые уже его получили.
///
/// ImmutableDictionary - сбалансированное дерево: одна операция O(log n) и несколько
/// мелких аллокаций. Здесь это приемлемо: записи редки, чтения - нет.
/// </summary>
internal sealed class OrderIndexState
{
    public static readonly OrderIndexState Empty = new(
        ImmutableDictionary<OrderId, OrderSnapshot>.Empty,
        ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>>.Empty);

    private readonly ImmutableDictionary<OrderId, OrderSnapshot> _byId;
    private readonly ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> _byStatus;

    private OrderIndexState(
        ImmutableDictionary<OrderId, OrderSnapshot> byId,
        ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> byStatus)
    {
        _byId = byId;
        _byStatus = byStatus;
    }

    public int Count => _byId.Count;

    public bool TryGet(OrderId orderId, out OrderSnapshot snapshot) => _byId.TryGetValue(orderId, out snapshot);

    public OrderIndexState Upsert(OrderSnapshot snapshot)
    {
        var byStatus = _byStatus;

        if (_byId.TryGetValue(snapshot.Id, out var existing))
        {
            if (existing.Status != snapshot.Status)
            {
                byStatus = RemoveFromBucket(byStatus, existing.Status, snapshot.Id);
            }
        }

        byStatus = AddToBucket(byStatus, snapshot.Status, snapshot.Id);

        return new OrderIndexState(_byId.SetItem(snapshot.Id, snapshot), byStatus);
    }

    /// <summary>Возвращает <c>this</c>, если удалять было нечего - вызывающий это увидит по ссылке.</summary>
    public OrderIndexState Remove(OrderId orderId)
    {
        if (!_byId.TryGetValue(orderId, out var existing))
        {
            return this;
        }

        return new OrderIndexState(
            _byId.Remove(orderId),
            RemoveFromBucket(_byStatus, existing.Status, orderId));
    }

    /// <summary>Материализуем массив: читатель получает независимую копию и не может испортить состояние.</summary>
    public IReadOnlyList<OrderSnapshot> ByStatus(OrderStatus status)
    {
        if (!_byStatus.TryGetValue(status, out var ids) || ids.Count == 0)
        {
            return Array.Empty<OrderSnapshot>();
        }

        var result = new OrderSnapshot[ids.Count];
        var index = 0;
        foreach (var id in ids)
        {
            result[index++] = _byId[id];
        }

        return result;
    }

    public IReadOnlyList<OrderSnapshot> Latest(int count)
    {
        var heap = new PriorityQueue<OrderSnapshot, DateTimeOffset>(Math.Min(count, Math.Max(_byId.Count, 1)));

        foreach (var snapshot in _byId.Values)
        {
            if (heap.Count < count)
            {
                heap.Enqueue(snapshot, snapshot.CreatedAt);
                continue;
            }

            heap.TryPeek(out _, out var oldestInHeap);
            if (snapshot.CreatedAt > oldestInHeap)
            {
                heap.Dequeue();
                heap.Enqueue(snapshot, snapshot.CreatedAt);
            }
        }

        var result = new OrderSnapshot[heap.Count];
        for (var i = result.Length - 1; i >= 0; i--)
        {
            result[i] = heap.Dequeue();
        }

        return result;
    }

    private static ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> AddToBucket(
        ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> byStatus,
        OrderStatus status,
        OrderId orderId)
    {
        if (byStatus.TryGetValue(status, out var ids))
        {
            return byStatus.SetItem(status, ids.Add(orderId));
        }

        return byStatus.Add(status, ImmutableHashSet.Create(orderId));
    }

    private static ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> RemoveFromBucket(
        ImmutableDictionary<OrderStatus, ImmutableHashSet<OrderId>> byStatus,
        OrderStatus status,
        OrderId orderId)
    {
        if (!byStatus.TryGetValue(status, out var ids))
        {
            return byStatus;
        }

        var updated = ids.Remove(orderId);
        return updated.IsEmpty ? byStatus.Remove(status) : byStatus.SetItem(status, updated);
    }
}
