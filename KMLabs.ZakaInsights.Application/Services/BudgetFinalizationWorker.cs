using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>
/// Generates immutable finalized-budget documents and sends the related emails outside the finalization request.
/// </summary>
public sealed class BudgetFinalizationWorker : BackgroundService
{
    private readonly IBudgetFinalizationWorkQueue _workQueue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BudgetFinalizationWorker> _logger;

    /// <summary>
    /// Creates a finalized-budget background worker.
    /// </summary>
    /// <param name="workQueue">The queue containing finalized budgets.</param>
    /// <param name="scopeFactory">The factory used to create a service scope for each budget.</param>
    /// <param name="logger">The logger used for background processing diagnostics.</param>
    public BudgetFinalizationWorker(
        IBudgetFinalizationWorkQueue workQueue,
        IServiceScopeFactory scopeFactory,
        ILogger<BudgetFinalizationWorker> logger)
    {
        _workQueue = workQueue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            BudgetFinalizationWorkItem workItem;
            try
            {
                workItem = await _workQueue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await ProcessAsync(workItem, stoppingToken);
        }
    }

    private async Task ProcessAsync(BudgetFinalizationWorkItem workItem, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var userExecutionContext = scope.ServiceProvider.GetRequiredService<IUserExecutionContext>();
        using var userScope = userExecutionContext.BeginScope(workItem.UserId);

        try
        {
            var deliveryService = scope.ServiceProvider.GetRequiredService<IBudgetDocumentDeliveryService>();
            await deliveryService.DeliverFinalizedAsync(workItem.BudgetId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Finalized budget documents could not be generated or delivered for budget {BudgetId} and user {UserId}.",
                workItem.BudgetId,
                workItem.UserId);
        }

        try
        {
            var notificationService = scope.ServiceProvider
                .GetRequiredService<IBudgetFinalizationNotificationService>();
            await notificationService.NotifyAsync(workItem.BudgetId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "The budget finalization notification could not be sent for budget {BudgetId} and user {UserId}.",
                workItem.BudgetId,
                workItem.UserId);
        }
    }
}
