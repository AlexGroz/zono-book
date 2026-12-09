namespace Zono.Core.Diagnostics;

/// <summary>
/// Куда складывать аудит. В учебном проекте - лог, в продакшене - файл/Kafka/хранилище.
/// Интерфейс позволяет тестировать воркер без логов.
/// </summary>
public interface IAuditSink
{
    void Write(IReadOnlyList<AuditRecord> batch);
}
