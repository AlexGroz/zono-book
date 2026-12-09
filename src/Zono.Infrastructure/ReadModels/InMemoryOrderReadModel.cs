using Zono.Application.Abstractions;
using Zono.Application.Orders;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Infrastructure.ReadModels;

/// <summary>
/// Проекция поверх OrderIndex. TODO (глава 2): запись снимков и выборки;
/// в главе 4 убрать блокировку за счёт copy-on-write.
/// </summary>
public sealed class InMemoryOrderReadModel : IOrderReadModel
{
    public void Upsert(OrderSnapshot snapshot) =>
        throw new NotImplementedException("Глава 2: InMemoryOrderReadModel.Upsert");

    public Task<IReadOnlyList<OrderSummary>> GetByStatusAsync(
        OrderStatus status,
        int limit,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 2: InMemoryOrderReadModel.GetByStatusAsync");

    public Task<IReadOnlyList<OrderSummary>> GetLatestAsync(int limit, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 2: InMemoryOrderReadModel.GetLatestAsync");
}
