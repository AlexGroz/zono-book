using Zono.Core.Indexing;

namespace Zono.Application.Abstractions;

/// <summary>
/// Очередь проекции: write-сторона складывает сюда снимки изменённых заказов,
/// воркер (глава 4) читает их и обновляет читающую модель.
///
/// Очередь ограничена: если воркер не успевает, запись начинает ждать (backpressure),
/// вместо того чтобы съесть всю память процесса.
/// </summary>
public interface IOrderProjectionQueue
{
    ValueTask EnqueueAsync(OrderSnapshot snapshot, CancellationToken cancellationToken);

    IAsyncEnumerable<OrderSnapshot> ReadAllAsync(CancellationToken cancellationToken);
}
