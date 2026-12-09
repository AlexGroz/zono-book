using Microsoft.Extensions.DependencyInjection;
using Zono.Application.Orders;
using Zono.Application.Orders.Formatting;

namespace Zono.Application;

/// <summary>
/// Регистрация слоя Application. Host (Api) не перечисляет use case'ы вручную.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<OrderService>();
        services.AddSingleton<OrderSummaryCsvBuilder>();
        return services;
    }
}
