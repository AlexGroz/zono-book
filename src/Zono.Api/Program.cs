using System.Text.Json.Serialization;
using Zono.Api.Endpoints;
using Zono.Api.Errors;
using Zono.Api.Serialization;
using Zono.Application;
using Zono.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Enum'ы в JSON - строками: контракт читаемее и устойчивее к перестановке значений.
// OrderId - плоской строкой, без обёртки {"value": ...}.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new OrderIdJsonConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<OrderNotFoundExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "zono-api" }));
app.MapOrderEndpoints();

app.Run();

/// <summary>Маркер для WebApplicationFactory в интеграционных тестах.</summary>
public partial class Program;
