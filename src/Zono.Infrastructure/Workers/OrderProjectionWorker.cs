using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zono.Application.Abstractions;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Workers;

/// <summary>
/// Читает очередь и обновляет проекцию. TODO (глава 4): цикл ReadAllAsync;
/// глава 5: счётчики и аудит.
/// </summary>
public sealed class OrderProjectionWorker : BackgroundService
{
    public OrderProjectionWorker(
        IOrderProjectionQueue queue,
        IOrderReadModel readModel,
        MetricsCounter metrics,
        SpscRingBuffer<AuditRecord> auditBuffer,
        SequenceGenerator sequence,
        ILogger<OrderProjectionWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(readModel);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(auditBuffer);
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(logger);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
}
