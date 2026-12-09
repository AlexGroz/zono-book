using Zono.Domain.Ordering;

namespace Zono.Core.Indexing;

/// <summary>
/// In-memory индекс заказов. TODO (глава 2): словарь по Id, вторичный индекс по статусу,
/// top-N через PriorityQueue. В главе 4 он станет copy-on-write.
/// </summary>
public sealed class OrderIndex
{
    public int Count =>
        throw new NotImplementedException("Глава 2: OrderIndex.Count");

    public bool TryGet(OrderId orderId, out OrderSnapshot snapshot) =>
        throw new NotImplementedException("Глава 2: OrderIndex.TryGet");

    public void Upsert(OrderSnapshot snapshot) =>
        throw new NotImplementedException("Глава 2: OrderIndex.Upsert");

    public bool Remove(OrderId orderId) =>
        throw new NotImplementedException("Глава 2: OrderIndex.Remove");

    public IReadOnlyList<OrderSnapshot> ByStatus(OrderStatus status) =>
        throw new NotImplementedException("Глава 2: OrderIndex.ByStatus");

    public IReadOnlyList<OrderSnapshot> Latest(int count) =>
        throw new NotImplementedException("Глава 2: OrderIndex.Latest");
}
