using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Zono.Application.Abstractions;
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
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.AddSingleton<IOrderReadModel, InMemoryOrderReadModel>();
        services.AddSingleton<IOrderProjectionQueue>(_ => new InMemoryOrderProjectionQueue());
        services.AddHostedService<OrderProjectionWorker>();
        return services;
    }
}
