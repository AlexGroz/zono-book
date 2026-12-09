using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Zono.Application.Abstractions;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;
using Zono.Infrastructure.Diagnostics;
using Zono.Infrastructure.Persistence.InMemory;
using Zono.Infrastructure.Queues;
using Zono.Infrastructure.ReadModels;
using Zono.Infrastructure.Time;
using Zono.Infrastructure.Workers;

namespace Zono.Infrastructure;

/// <summary>
/// Единственное место, где собирается "как" (адаптеры), в отличие от "что" в Application.
/// </summary>
public static class DependencyInjection
{
    public const int AuditBufferCapacity = 4096;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.AddSingleton<IOrderReadModel, InMemoryOrderReadModel>();

        // Конкретный тип регистрируется отдельно: диагностический эндпоинт читает глубину очереди.
        services.AddSingleton<InMemoryOrderProjectionQueue>();
        services.AddSingleton<IOrderProjectionQueue>(sp => sp.GetRequiredService<InMemoryOrderProjectionQueue>());

        // Глава 5: lock-free примитивы и их потребители.
        services.AddSingleton<MetricsCounter>();
        services.AddSingleton<SequenceGenerator>();
        services.AddSingleton(_ => new SpscRingBuffer<AuditRecord>(AuditBufferCapacity));
        services.AddSingleton<IAuditSink, LoggingAuditSink>();

        services.AddHostedService<OrderProjectionWorker>();
        services.AddHostedService<AuditFlushWorker>();
        return services;
    }
}
