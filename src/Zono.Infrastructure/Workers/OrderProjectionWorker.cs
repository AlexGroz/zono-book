using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zono.Application.Abstractions;

namespace Zono.Infrastructure.Workers;

/// <summary>
/// Единственный потребитель очереди проекции: читает снимки и обновляет читающую модель.
///
/// Свойства, которые важны в эксплуатации:
///   * читает до отмены stoppingToken, а не "пока не упадёт";
///   * штатная отмена не логируется как ошибка;
///   * ожидание элемента в очереди не блокирует поток (асинхронный ReadAllAsync).
///
/// Дочитывание очереди при остановке (drain) включим в главе 16, когда появится
/// graceful shutdown на уровне хоста.
/// </summary>
public sealed class OrderProjectionWorker : BackgroundService
{
    private readonly IOrderProjectionQueue _queue;
    private readonly IOrderReadModel _readModel;
    private readonly ILogger<OrderProjectionWorker> _logger;

    public OrderProjectionWorker(
        IOrderProjectionQueue queue,
        IOrderReadModel readModel,
        ILogger<OrderProjectionWorker> logger)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _readModel = readModel ?? throw new ArgumentNullException(nameof(readModel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Order projection worker started");

        try
        {
            await foreach (var snapshot in _queue.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                _readModel.Upsert(snapshot);
                _logger.LogDebug("Order {OrderId} projected (version {Version})", snapshot.Id, snapshot.Version);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Order projection worker is stopping");
        }
        finally
        {
            _logger.LogInformation("Order projection worker stopped");
        }
    }
}
