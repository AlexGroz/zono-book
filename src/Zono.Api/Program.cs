using System.Text.Json.Serialization;
using Serilog;
using Zono.Api.Endpoints;
using Zono.Api.Errors;
using Zono.Api.Serialization;
using Zono.Application;
using Zono.Core.Concurrency;
using Zono.Core.Diagnostics;
using Zono.Infrastructure;
using Zono.Infrastructure.Queues;

var builder = WebApplication.CreateBuilder(args);

// Глава 1: структурное логирование. Конфигурация — в appsettings (секция Serilog),
// код только подключает её. Уровни и sinks меняются без пересборки.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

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

// Один структурный лог на HTTP-запрос: метод, путь, статус, длительность.
app.UseSerilogRequestLogging();

app.UseExceptionHandler();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "zono-api" }));
app.MapOrderEndpoints();

// Глава 5: снимок lock-free счётчиков, глубина очереди проекции и заполнение аудит-буфера.
app.MapGet("/internal/diagnostics", (
    MetricsCounter metrics,
    InMemoryOrderProjectionQueue queue,
    SpscRingBuffer<AuditRecord> auditBuffer) => Results.Ok(new
{
    metrics = metrics.Snapshot(),
    projectionQueue = new { depth = queue.Count, capacity = queue.Capacity },
    auditBuffer = new { depth = auditBuffer.Count, capacity = auditBuffer.Capacity },
}));

app.Run();

/// <summary>Маркер для WebApplicationFactory в интеграционных тестах.</summary>
public partial class Program;
