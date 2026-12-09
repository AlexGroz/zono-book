using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Zono.Application.Abstractions;
using Zono.Infrastructure.Persistence.InMemory;
using Zono.Infrastructure.ReadModels;
using Zono.Infrastructure.Time;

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
        return services;
    }
}
