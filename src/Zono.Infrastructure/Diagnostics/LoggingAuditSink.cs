using Microsoft.Extensions.Logging;
using Zono.Core.Diagnostics;

namespace Zono.Infrastructure.Diagnostics;

/// <summary>
/// Приёмник аудита. TODO (глава 5): писать батч структурными сообщениями.
/// </summary>
public sealed class LoggingAuditSink : IAuditSink
{
    public LoggingAuditSink(ILogger<LoggingAuditSink> logger) =>
        ArgumentNullException.ThrowIfNull(logger);

    public void Write(IReadOnlyList<AuditRecord> batch) =>
        throw new NotImplementedException("Глава 5: LoggingAuditSink.Write");
}
