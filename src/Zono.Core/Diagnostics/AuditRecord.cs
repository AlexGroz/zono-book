using Zono.Domain.Ordering;

namespace Zono.Core.Diagnostics;

/// <summary>
/// Запись аудита проекции. Значимый тип: producer и consumer обмениваются копиями
/// через кольцевой буфер, без объектов в куче и без блокировок.
/// </summary>
public readonly record struct AuditRecord(
    long Sequence,
    OrderId OrderId,
    OrderStatus Status,
    int Version,
    decimal Total,
    DateTimeOffset OccurredAt);
