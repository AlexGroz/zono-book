using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Workers;

/// <summary>
/// Выгребает аудит из SPSC-буфера пачками. TODO (глава 5): батчи, интервал, дренаж в finally.
/// </summary>
public sealed class AuditFlushWorker : BackgroundService
{
    public AuditFlushWorker(
        SpscRingBuffer<AuditRecord> buffer,
        IAuditSink sink,
        MetricsCounter metrics,
        ILogger<AuditFlushWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(logger);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
}
