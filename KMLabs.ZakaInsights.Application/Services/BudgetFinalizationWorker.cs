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
/// Generates immutable finalized-budget documents and sends the related emails outside the finalization request.
/// </summary>
public sealed class BudgetFinalizationWorker : BackgroundService
{
    private readonly IMessageQueueConsumer _messageQueueConsumer;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BudgetFinalizationQueueOptions _options;
    private readonly ILogger<BudgetFinalizationWorker> _logger;
    private IAsyncDisposable? _consumerRegistration;

    /// <summary>
    /// Creates a finalized-budget background worker.
    /// </summary>
    /// <param name="messageQueueConsumer">The RabbitMQ consumer used to receive finalized-budget work.</param>
    /// <param name="scopeFactory">The factory used to create a service scope for each budget.</param>
    /// <param name="options">The finalized-budget queue configuration.</param>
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

    private async Task ProcessAsync(BudgetFinalizationWorkItem workItem, CancellationToken ct)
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
