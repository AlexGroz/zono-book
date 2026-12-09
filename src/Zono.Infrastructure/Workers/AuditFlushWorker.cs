using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Workers;

/// <summary>
/// Единственный consumer аудит-буфера: выгребает записи пачками и отдаёт в sink.
///
/// Почему отдельный воркер, а не чтение в HTTP-обработчике: SPSC допускает ровно одного
/// потребителя, а запросов может быть много. Плюс батчи дешевле, чем запись по одной.
/// </summary>
public sealed class AuditFlushWorker : BackgroundService
{
    private const int BatchSize = 256;

    private static readonly TimeSpan FlushInterval = TimeSpan.FromMilliseconds(100);

    private readonly SpscRingBuffer<AuditRecord> _buffer;
    private readonly IAuditSink _sink;
    private readonly MetricsCounter _metrics;
    private readonly ILogger<AuditFlushWorker> _logger;

    public AuditFlushWorker(
        SpscRingBuffer<AuditRecord> buffer,
        IAuditSink sink,
        MetricsCounter metrics,
        ILogger<AuditFlushWorker> logger)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Audit flush worker started");
        var batch = new List<AuditRecord>(BatchSize);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                while (batch.Count < BatchSize && _buffer.TryDequeue(out var record))
                {
                    batch.Add(record);
                }

                if (batch.Count == 0)
                {
                    await Task.Delay(FlushInterval, stoppingToken).ConfigureAwait(false);
                    continue;
                }

                _sink.Write(batch);
                _metrics.AddFlushed(batch.Count);
                batch.Clear();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Audit flush worker is stopping");
        }
        finally
        {
            // Дренаж при остановке: не теряем то, что уже успели положить в буфер.
            while (_buffer.TryDequeue(out var record))
            {
                batch.Add(record);
            }

            if (batch.Count > 0)
            {
                _sink.Write(batch);
                _metrics.AddFlushed(batch.Count);
            }

            _logger.LogInformation("Audit flush worker stopped");
        }
    }
}
