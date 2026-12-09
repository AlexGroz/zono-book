using System.Threading.Channels;
using Zono.Application.Abstractions;
using Zono.Core.Indexing;

namespace Zono.Infrastructure.Queues;

/// <summary>
/// Ограниченная очередь проекции на System.Threading.Channels.
///
/// Почему Channel, а не BlockingCollection:
///   * полностью асинхронные чтение и запись (никаких заблокированных потоков);
///   * BoundedChannelFullMode.Wait даёт backpressure: писатель ждёт, память не растёт;
///   * SingleReader оптимизирует реализацию под одного воркера-читателя.
///
/// Capacity не бесконечна специально: переполнение должно превращаться в задержку,
/// а не в OutOfMemory.
/// </summary>
public sealed class InMemoryOrderProjectionQueue : IOrderProjectionQueue
{
    public const int DefaultCapacity = 1024;

    private readonly Channel<OrderSnapshot> _channel;

    public InMemoryOrderProjectionQueue(int capacity = DefaultCapacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be positive.");
        }

        _channel = Channel.CreateBounded<OrderSnapshot>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false,
        });

        Capacity = capacity;
    }

    public int Capacity { get; }

    /// <summary>Сколько элементов ждёт обработки (диагностика и метрики).</summary>
    public int Count => _channel.Reader.Count;

    public ValueTask EnqueueAsync(OrderSnapshot snapshot, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(snapshot, cancellationToken);

    public IAsyncEnumerable<OrderSnapshot> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);

    /// <summary>Пробует забрать элемент без ожидания. Нужно тестам и диагностике.</summary>
    public bool TryRead(out OrderSnapshot snapshot) => _channel.Reader.TryRead(out snapshot);

    /// <summary>Завершает очередь: читатель дочитает остаток и получит завершение.</summary>
    public bool Complete() => _channel.Writer.TryComplete();
}
