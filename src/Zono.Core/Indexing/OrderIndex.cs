using System.Diagnostics.CodeAnalysis;
using Zono.Domain.Ordering;

namespace Zono.Core.Indexing;

/// <summary>
/// In-memory индекс заказов: O(1) доступ по Id и по статусу, O(k * log n) для top-N.
///
/// Устройство:
///   * Dictionary&lt;OrderId, Order&gt;      - первичный доступ по ключу (хеш-таблица);
///   * Dictionary&lt;OrderStatus, HashSet&lt;OrderId&gt;&gt; - вторичный индекс по статусу;
///   * PriorityQueue&lt;Order, DateTimeOffset&gt; - выборка k самых новых за O(n log k), без полной сортировки.
///
/// ВАЖНО: класс НЕ потокобезопасен - это осознанное решение главы 2.
/// В главе 4 он станет lock-free для чтения (copy-on-write + Interlocked.CompareExchange).
/// </summary>
public sealed class OrderIndex
{
    private readonly Dictionary<OrderId, Order> _byId = new();

    // Статус хранится отдельно, а не читается из агрегата: агрегат мутабельный и общий,
    // к моменту Upsert его Status уже может быть новым. Вторичный индекс обязан
    // помнить, в какой корзине он реально лежит.
    private readonly Dictionary<OrderId, OrderStatus> _statusById = new();
    private readonly Dictionary<OrderStatus, HashSet<OrderId>> _byStatus = new();

    public int Count => _byId.Count;

    public bool TryGet(OrderId orderId, [NotNullWhen(true)] out Order? order) => _byId.TryGetValue(orderId, out order);

    /// <summary>
    /// Вставка или обновление. O(1) в среднем: хеш OrderId считается по Guid без боксинга
    /// (record struct реализует IEquatable&lt;OrderId&gt;).
    /// </summary>
    public void Upsert(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (_statusById.TryGetValue(order.Id, out var previousStatus) && previousStatus != order.Status)
        {
            RemoveFromStatusIndex(previousStatus, order.Id);
        }

        _byId[order.Id] = order;
        _statusById[order.Id] = order.Status;
        AddToStatusIndex(order.Status, order.Id);
    }

    public bool Remove(OrderId orderId)
    {
        if (!_byId.Remove(orderId))
        {
            return false;
        }

        if (_statusById.Remove(orderId, out var previousStatus))
        {
            RemoveFromStatusIndex(previousStatus, orderId);
        }

        return true;
    }

    /// <summary>Все заказы в статусе. Материализуем в List: вызывающий не должен видеть изменяемый индекс.</summary>
    public IReadOnlyCollection<Order> ByStatus(OrderStatus status)
    {
        if (!_byStatus.TryGetValue(status, out var ids) || ids.Count == 0)
        {
            return Array.Empty<Order>();
        }

        var result = new List<Order>(ids.Count);
        foreach (var id in ids)
        {
            result.Add(_byId[id]);
        }

        return result;
    }

    /// <summary>
    /// k самых новых заказов, новые первыми. Держим min-heap размера k по CreatedAt:
    /// каждый заказ стоит O(log k) вместо O(n log n) полной сортировки.
    /// </summary>
    public IReadOnlyList<Order> Latest(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be positive.");
        }

        var heap = new PriorityQueue<Order, DateTimeOffset>(Math.Min(count, Math.Max(_byId.Count, 1)));

        foreach (var order in _byId.Values)
        {
            if (heap.Count < count)
            {
                heap.Enqueue(order, order.CreatedAt);
                continue;
            }

            heap.TryPeek(out _, out var oldestInHeap);
            if (order.CreatedAt > oldestInHeap)
            {
                heap.Dequeue();
                heap.Enqueue(order, order.CreatedAt);
            }
        }

        // PriorityQueue отдаёт элементы от меньшего приоритета к большему: разворачиваем.
        var result = new Order[heap.Count];
        for (var i = result.Length - 1; i >= 0; i--)
        {
            result[i] = heap.Dequeue();
        }

        return result;
    }

    private void AddToStatusIndex(OrderStatus status, OrderId orderId)
    {
        if (!_byStatus.TryGetValue(status, out var ids))
        {
            ids = new HashSet<OrderId>();
            _byStatus.Add(status, ids);
        }

        ids.Add(orderId);
    }

    private void RemoveFromStatusIndex(OrderStatus status, OrderId orderId)
    {
        if (_byStatus.TryGetValue(status, out var ids))
        {
            ids.Remove(orderId);
        }
    }
}
