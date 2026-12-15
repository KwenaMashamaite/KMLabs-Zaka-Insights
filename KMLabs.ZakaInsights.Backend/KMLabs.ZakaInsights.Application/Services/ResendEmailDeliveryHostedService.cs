using KMLabs.Auditing;
using KMLabs.Notifications.Models;
using KMLabs.Notifications.Options;
using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Models;
using KMLabs.Queueing.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Delivers the existing notification queue through Resend, using the same queue retry policy.</summary>
public sealed class ResendEmailDeliveryHostedService(
    IMessageQueueConsumer consumer,
    IServiceScopeFactory scopeFactory,
    IOptions<EmailQueueOptions> options,
    ILogger<ResendEmailDeliveryHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queue = options.Value;
        var retries = new QueueRetryOptions
        {
            MaxRetries = queue.MaxRetries,
            RetryDelay = TimeSpan.FromSeconds(queue.RetryDelaySeconds)
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var registration = await consumer.ConsumeAsync<EmailMessage>(
                    queue.QueueName, DeliverAsync, retries, stoppingToken);
                logger.LogInformation("Resend email queue consumer started for {QueueName}.", queue.QueueName);
                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Resend email queue consumer for {QueueName} stopped. Retrying.", queue.QueueName);
                await Task.Delay(retries.RetryDelay, stoppingToken);
            }
        }
    }

    private async Task DeliverAsync(EmailMessage message, QueueMessageContext context, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var auditWriters = scope.ServiceProvider.GetServices<IAuditEventWriter>();

        Task RecordAsync(string eventName, AuditOutcome outcome, string? reason, CancellationToken token) =>
            auditWriters.WriteSafelyAsync(new AuditEvent(
                Id: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                Source: "KMLabs.Notifications",
                EventName: eventName,
                Outcome: outcome,
                CorrelationId: message.NotificationId.ToString("D"),
                AttemptNumber: context.DeliveryAttempt,
                Message: reason,
                Metadata: new Dictionary<string, string?>
                {
                    ["channel"] = "email",
                    ["deliveryMethod"] = "resend",
                    ["queueName"] = options.Value.QueueName
                }), logger, token);

        await RecordAsync("notification.delivery.attempted", AuditOutcome.Pending, null, ct);
        try
        {
            await scope.ServiceProvider.GetRequiredService<ResendEmailSender>().SendAsync(message, ct);
            await RecordAsync("notification.delivered", AuditOutcome.Succeeded, null, CancellationToken.None);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            await RecordAsync("notification.delivery.cancelled", AuditOutcome.Cancelled,
                "The delivery was cancelled.", CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            var reason = ex is HttpRequestException { StatusCode: { } status }
                ? $"Resend rejected the email (HTTP {(int)status})."
                : "Resend email delivery failed.";
            var retry = context.DeliveryAttempt <= context.MaximumRetries;
            await RecordAsync("notification.delivery.failed", AuditOutcome.Failed, reason, CancellationToken.None);
            await RecordAsync(retry ? "notification.delivery.retry-scheduled" : "notification.delivery.abandoned",
                retry ? AuditOutcome.RetryPending : AuditOutcome.Abandoned, reason, CancellationToken.None);
            throw;
        }
    }
}
