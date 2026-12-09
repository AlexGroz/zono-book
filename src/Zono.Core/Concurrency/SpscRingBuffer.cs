namespace Zono.Core.Concurrency;

/// <summary>
/// Lock-free SPSC-буфер. TODO (глава 5): индексы, Volatile, паддинг, проверки full/empty.
/// </summary>
public sealed class SpscRingBuffer<T>
    where T : struct
{
    private readonly T[] _buffer;

    public SpscRingBuffer(int capacity)
    {
        _buffer = new T[capacity];
    }

    public int Capacity => _buffer.Length;

    public int Count =>
        throw new NotImplementedException("Глава 5: SpscRingBuffer.Count");

    public bool TryEnqueue(in T item) =>
        throw new NotImplementedException("Глава 5: SpscRingBuffer.TryEnqueue");

    public bool TryDequeue(out T item) =>
        throw new NotImplementedException("Глава 5: SpscRingBuffer.TryDequeue");
}
