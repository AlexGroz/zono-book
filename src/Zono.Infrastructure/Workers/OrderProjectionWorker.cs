using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zono.Application.Abstractions;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Workers;

/// <summary>
/// Единственный потребитель очереди проекции: читает снимки и обновляет читающую модель.
///
/// С главы 5 воркер - это producer для аудита:
///   * инкрементирует счётчик без блокировки (Interlocked + паддинг);
///   * складывает запись аудита в SPSC ring buffer, не вставая в очередь и не аллоцируя;
///   * если буфер полон - инкрементирует dropped и идёт дальше: терять аудит дешевле,
///     чем останавливать проекцию.
///
/// Читает до отмены stoppingToken; штатная отмена не логируется как ошибка.
/// </summary>
public sealed class OrderProjectionWorker : BackgroundService
{
    private readonly IOrderProjectionQueue _queue;
    private readonly IOrderReadModel _readModel;
    private readonly MetricsCounter _metrics;
    private readonly SpscRingBuffer<AuditRecord> _auditBuffer;
    private readonly SequenceGenerator _sequence;
    private readonly ILogger<OrderProjectionWorker> _logger;

    public OrderProjectionWorker(
        IOrderProjectionQueue queue,
        IOrderReadModel readModel,
        MetricsCounter metrics,
        SpscRingBuffer<AuditRecord> auditBuffer,
        SequenceGenerator sequence,
        ILogger<OrderProjectionWorker> logger)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _readModel = readModel ?? throw new ArgumentNullException(nameof(readModel));
        _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        _auditBuffer = auditBuffer ?? throw new ArgumentNullException(nameof(auditBuffer));
        _sequence = sequence ?? throw new ArgumentNullException(nameof(sequence));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Order projection worker started");

        try
        {
            await foreach (var snapshot in _queue.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                _readModel.Upsert(snapshot);
                _metrics.IncrementIndexed();

                var record = new AuditRecord(
                    _sequence.Next(),
                    snapshot.Id,
                    snapshot.Status,
                    snapshot.Version,
                    snapshot.Total,
                    snapshot.UpdatedAt);

                if (!_auditBuffer.TryEnqueue(record))
                {
                    _metrics.IncrementDropped();
                }

                _logger.LogDebug("Order {OrderId} projected (version {Version})", snapshot.Id, snapshot.Version);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Order projection worker is stopping");
        }
        finally
        {
            _logger.LogInformation("Order projection worker stopped");
        }
    }
}
