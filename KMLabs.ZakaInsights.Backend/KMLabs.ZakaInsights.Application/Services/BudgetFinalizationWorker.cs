using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Options;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>
/// Processes budget documents and notifications outside the originating API request.
/// </summary>
public sealed class BudgetFinalizationWorker : BackgroundService
{
    private readonly IMessageQueueConsumer _messageQueueConsumer;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BudgetFinalizationQueueOptions _options;
    private readonly ILogger<BudgetFinalizationWorker> _logger;
    private IAsyncDisposable? _consumerRegistration;

    /// <summary>
    /// Creates a budget background worker.
    /// </summary>
    /// <param name="messageQueueConsumer">The RabbitMQ consumer used to receive budget work.</param>
    /// <param name="scopeFactory">The factory used to create a service scope for each budget.</param>
    /// <param name="options">The budget work queue configuration.</param>
    /// <param name="logger">The logger used for background processing diagnostics.</param>
    public BudgetFinalizationWorker(
        IMessageQueueConsumer messageQueueConsumer,
        IServiceScopeFactory scopeFactory,
        IOptions<BudgetFinalizationQueueOptions> options,
        ILogger<BudgetFinalizationWorker> logger)
    {
        _messageQueueConsumer = messageQueueConsumer;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retryOptions = new QueueRetryOptions
        {
            MaxRetries = _options.MaxRetries,
            RetryDelay = TimeSpan.FromSeconds(_options.RetryDelaySeconds)
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _consumerRegistration = await _messageQueueConsumer
                    .ConsumeAsync<BudgetFinalizationWorkItem>(
                        _options.QueueName,
                        ProcessAsync,
                        retryOptions,
                        stoppingToken);

                _logger.LogInformation(
                    "Budget finalization queue consumer started for {QueueName}.",
                    _options.QueueName);

                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Budget finalization queue consumer for {QueueName} failed. Retrying in {RetryDelay}.",
                    _options.QueueName,
                    retryOptions.RetryDelay);

                await DisposeConsumerAsync();
                await Task.Delay(retryOptions.RetryDelay, stoppingToken);
            }
        }
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await DisposeConsumerAsync();
        await base.StopAsync(cancellationToken);
    }

    /// <summary>
    /// Processes one queued budget operation within its owner's execution scope.
    /// </summary>
    /// <param name="workItem">The queued operation and owning user.</param>
    /// <param name="ct">A token used to cancel background processing.</param>
    internal async Task ProcessAsync(BudgetFinalizationWorkItem workItem, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var userExecutionContext = scope.ServiceProvider.GetRequiredService<IUserExecutionContext>();
        using var userScope = userExecutionContext.BeginScope(workItem.UserId);

        switch (workItem.WorkType)
        {
            case BudgetFinalizationWorkType.DocumentDelivery:
                var deliveryService = scope.ServiceProvider
                    .GetRequiredService<IBudgetDocumentDeliveryService>();
                await deliveryService.DeliverFinalizedAsync(workItem.BudgetId, ct);
                break;
            case BudgetFinalizationWorkType.Notification:
                var notificationService = scope.ServiceProvider
                    .GetRequiredService<IBudgetFinalizationNotificationService>();
                await notificationService.NotifyAsync(workItem.BudgetId, ct);
                break;
            case BudgetFinalizationWorkType.RequestedDocumentDelivery:
                if (string.IsNullOrWhiteSpace(workItem.DocumentId))
                {
                    throw new InvalidOperationException(
                        "A document identifier is required for requested document delivery.");
                }

                var requestedDocumentDeliveryService = scope.ServiceProvider
                    .GetRequiredService<IBudgetDocumentDeliveryService>();
                await requestedDocumentDeliveryService.DeliverAsync(workItem.DocumentId, ct);
                break;
            case BudgetFinalizationWorkType.InterimDocumentDelivery:
                if (workItem.BudgetId <= 0 || !workItem.ReportThrough.HasValue)
                {
                    throw new InvalidOperationException(
                        "A budget identifier and reporting date are required for interim document delivery.");
                }

                var interimDocumentDeliveryService = scope.ServiceProvider
                    .GetRequiredService<IBudgetDocumentDeliveryService>();
                await interimDocumentDeliveryService.DeliverInterimAsync(
                    workItem.BudgetId,
                    workItem.ReportThrough.Value,
                    ct);
                break;
            default:
                throw new InvalidOperationException(
                    $"Unsupported budget finalization work type '{workItem.WorkType}'.");
        }
    }

    private async Task DisposeConsumerAsync()
    {
        if (_consumerRegistration == null)
        {
            return;
        }

        await _consumerRegistration.DisposeAsync();
        _consumerRegistration = null;
    }
}
