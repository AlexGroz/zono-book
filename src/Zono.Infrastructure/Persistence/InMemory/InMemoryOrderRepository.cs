using Zono.Application.Abstractions;
using Zono.Domain.Ordering;

namespace Zono.Infrastructure.Persistence.InMemory;

/// <summary>
/// Репозиторий в памяти. TODO (глава 1): хранение, защита от дубля, явное сохранение.
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    public Task AddAsync(Order order, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: InMemoryOrderRepository.AddAsync");

    public Task<Order?> FindAsync(OrderId orderId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: InMemoryOrderRepository.FindAsync");

    public Task SaveAsync(Order order, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Глава 1: InMemoryOrderRepository.SaveAsync");
}
