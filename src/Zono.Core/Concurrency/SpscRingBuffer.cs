namespace Zono.Core.Concurrency;

/// <summary>
/// Lock-free кольцевой буфер для схемы single producer / single consumer (SPSC).
///
/// Как это работает:
///   * буфер фиксированного размера (степень двойки), индекс = позиция &amp; маска;
///   * producer пишет элемент в слот, затем публикует новую head через Volatile.Write;
///   * consumer читает head (Volatile.Read), затем элемент, затем публикует tail;
///   * порядок публикации гарантирует, что consumer не увидит слот раньше записи,
///     а producer не перезапишет ещё не прочитанный элемент.
///
/// Ограничения (важно для интервью):
///   * ровно один producer и ровно один consumer: два потребителя сломают порядок;
///   * при переполнении элемент НЕ вытесняется - TryEnqueue возвращает false,
///     решение (потерять, подождать, посчитать метрику) принимает вызывающий;
///   * абсолютные позиции растут монотонно: переполнение long наступит после 2^63 операций.
/// </summary>
public sealed class SpscRingBuffer<T>
    where T : struct
{
    private readonly T[] _buffer;
    private readonly int _mask;

    // head и tail - в разных кэш-линиях: producer и consumer не "дерутся" за одну линию.
    private PaddedLong _head;
    private PaddedLong _tail;

    public SpscRingBuffer(int capacity)
    {
        if (capacity < 2 || (capacity & (capacity - 1)) != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                capacity,
                "Capacity must be a power of two and at least 2.");
        }

        _buffer = new T[capacity];
        _mask = capacity - 1;
    }

    public int Capacity => _buffer.Length;

    /// <summary>Сколько элементов сейчас в буфере (приблизительно: два независимых чтения).</summary>
    public int Count
    {
        get
        {
            var head = Volatile.Read(ref _head.Value);
            var tail = Volatile.Read(ref _tail.Value);
            return (int)(head - tail);
        }
    }

    /// <summary>Вызывается только из потока-producer.</summary>
    public bool TryEnqueue(in T item)
    {
        var head = Volatile.Read(ref _head.Value);
        var tail = Volatile.Read(ref _tail.Value);

        if (head - tail >= _buffer.Length)
        {
            return false; // буфер полон
        }

        _buffer[(int)(head & _mask)] = item;

        // Release-запись: элемент должен стать видимым раньше новой head.
        Volatile.Write(ref _head.Value, head + 1);
        return true;
    }

    /// <summary>Вызывается только из потока-consumer.</summary>
    public bool TryDequeue(out T item)
    {
        var tail = Volatile.Read(ref _tail.Value);
        var head = Volatile.Read(ref _head.Value);

        if (tail == head)
        {
            item = default;
            return false; // буфер пуст
        }

        item = _buffer[(int)(tail & _mask)];

        // Release-запись: элемент прочитан, слот можно переиспользовать.
        Volatile.Write(ref _tail.Value, tail + 1);
        return true;
    }
}
