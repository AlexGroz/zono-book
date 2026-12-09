using Microsoft.Extensions.Logging;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Diagnostics;

/// <summary>
/// Простейший приёмник аудита: пишет батч в лог. Уровень Debug выбран осознанно:
/// аудит объёмный, и в учебном запуске он не должен забивать консоль.
/// В продакшене здесь был бы sink в Kafka/файл/ClickHouse.
/// </summary>
public sealed class LoggingAuditSink : IAuditSink
{
    private readonly ILogger<LoggingAuditSink> _logger;

    public LoggingAuditSink(ILogger<LoggingAuditSink> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Write(IReadOnlyList<AuditRecord> batch)
    {
        for (var i = 0; i < batch.Count; i++)
        {
            var record = batch[i];
            _logger.LogDebug(
                "audit #{Sequence}: order {OrderId} -> {Status} v{Version} total {Total} at {OccurredAt}",
                record.Sequence,
                record.OrderId,
                record.Status,
                record.Version,
                record.Total,
                record.OccurredAt);
        }
    }
}
