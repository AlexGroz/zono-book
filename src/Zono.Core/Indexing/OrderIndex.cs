using Zono.Domain.Ordering;

namespace Zono.Core.Indexing;

/// <summary>
/// Индекс заказов с lock-free чтением (глава 4).
///
/// Устройство: одно поле-ссылка на неизменяемое состояние. Читатель делает
/// Volatile.Read и работает с целостным снимком без блокировок. Писатель строит новое
/// состояние и публикует его через Interlocked.CompareExchange: если кто-то успел раньше,
/// цикл повторяется на свежем снимке (классический CAS-цикл, глава 5 разбирает его по шагам).
///
/// Компромисс: под высокой конкуренцией писателей CAS-цикл может крутиться.
/// У нас писателей мало (по одному воркеру на сервис), читателей - много.
/// </summary>
public sealed class OrderIndex
{
    private OrderIndexState _current = OrderIndexState.Empty;

    public int Count => Volatile.Read(ref _current).Count;

    public bool TryGet(OrderId orderId, out OrderSnapshot snapshot) =>
        Volatile.Read(ref _current).TryGet(orderId, out snapshot);

    public void Upsert(OrderSnapshot snapshot)
    {
        while (true)
        {
            var current = Volatile.Read(ref _current);
            var next = current.Upsert(snapshot);

            if (ReferenceEquals(Interlocked.CompareExchange(ref _current, next, current), current))
            {
                return;
            }

            // Проиграли гонку: перечитываем снимок и пробуем снова.
        }
    }

    public bool Remove(OrderId orderId)
    {
        while (true)
        {
            var current = Volatile.Read(ref _current);
            var next = current.Remove(orderId);

            if (ReferenceEquals(next, current))
            {
                return false;
            }

            if (ReferenceEquals(Interlocked.CompareExchange(ref _current, next, current), current))
            {
                return true;
            }
        }
    }

    public IReadOnlyList<OrderSnapshot> ByStatus(OrderStatus status) =>
        Volatile.Read(ref _current).ByStatus(status);

    public IReadOnlyList<OrderSnapshot> Latest(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be positive.");
        }

        return Volatile.Read(ref _current).Latest(count);
    }
}
