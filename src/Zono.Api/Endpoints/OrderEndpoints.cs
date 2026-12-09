using Zono.Api.Contracts;
using Zono.Application.Orders;
using Zono.Domain.Ordering;

namespace Zono.Api.Endpoints;

/// <summary>
/// Тонкий HTTP-слой: разобрать запрос, вызвать use case, вернуть ответ.
/// Никаких бизнес-проверок здесь нет - они в домене.
/// </summary>
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/orders").WithTags("Orders");

        orders.MapGet("/", async (
            OrderStatus? status,
            int? limit,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var take = limit ?? 20;

            var items = status is null
                ? await service.GetLatestAsync(take, cancellationToken)
                : await service.GetByStatusAsync(status.Value, take, cancellationToken);

            return Results.Ok(new { count = items.Count, items });
        });

        orders.MapGet("/latest", async (
            int? limit,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var items = await service.GetLatestAsync(limit ?? 10, cancellationToken);
            return Results.Ok(new { count = items.Count, items });
        });

        orders.MapPost("/", async (
            CreateOrderRequest request,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var order = await service.CreateAsync(request.ToCommand(), cancellationToken);
            return Results.Created($"/api/orders/{order.Id}", order);
        });

        orders.MapGet("/{id}", async (
            string id,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var order = await service.GetAsync(OrderId.Parse(id), cancellationToken);
            return Results.Ok(order);
        });

        orders.MapPost("/{id}/confirm", async (
            string id,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var order = await service.ConfirmAsync(OrderId.Parse(id), cancellationToken);
            return Results.Ok(order);
        });

        orders.MapPost("/{id}/cancel", async (
            string id,
            CancelOrderRequest request,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var order = await service.CancelAsync(OrderId.Parse(id), request.Reason, cancellationToken);
            return Results.Ok(order);
        });

        return app;
    }
}
