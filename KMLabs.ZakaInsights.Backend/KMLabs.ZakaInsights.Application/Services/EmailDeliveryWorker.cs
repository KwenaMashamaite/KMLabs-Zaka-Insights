using KMLabs.Auditing;
using KMLabs.Notifications.Models;
using KMLabs.Notifications.Options;
using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Models;
using KMLabs.Queueing.Options;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Delivers queued email messages through the configured transport.
    /// </summary>
    public sealed class EmailDeliveryWorker : BackgroundService
    {
        private readonly IMessageQueueConsumer _consumer;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IOptions<EmailQueueOptions> _options;
        private readonly ILogger<EmailDeliveryWorker> _logger;

        /// <summary>
        /// Creates a new email delivery worker.
        /// </summary>
        /// <param name="consumer">The consumer used to receive email messages.</param>
        /// <param name="scopeFactory">The factory used to resolve scoped delivery services.</param>
        /// <param name="options">The queue and retry settings.</param>
        /// <param name="logger">The logger used for delivery diagnostics.</param>
        public EmailDeliveryWorker(
            IMessageQueueConsumer consumer,
            IServiceScopeFactory scopeFactory,
            IOptions<EmailQueueOptions> options,
            ILogger<EmailDeliveryWorker> logger)
        {
            _consumer = consumer;
            _scopeFactory = scopeFactory;
            _options = options;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var queue = _options.Value;
            var retries = new QueueRetryOptions
            {
                MaxRetries = queue.MaxRetries,
                RetryDelay = TimeSpan.FromSeconds(queue.RetryDelaySeconds)
            };

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var registration = await _consumer.ConsumeAsync<EmailMessage>(
                        queue.QueueName, DeliverAsync, retries, stoppingToken);
                    _logger.LogInformation("Email queue consumer started for {QueueName}.", queue.QueueName);
                    await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Email queue consumer for {QueueName} stopped. Retrying.", queue.QueueName);
                    await Task.Delay(retries.RetryDelay, stoppingToken);
                }
            }
        }

        private async Task DeliverAsync(EmailMessage message, QueueMessageContext context, CancellationToken ct)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var transport = scope.ServiceProvider.GetRequiredService<IEmailTransport>();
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
                        ["deliveryMethod"] = transport.DeliveryMethod,
                        ["queueName"] = _options.Value.QueueName
                    }), _logger, token);

            await RecordAsync("notification.delivery.attempted", AuditOutcome.Pending, null, ct);
            try
            {
                await transport.SendAsync(new EmailDeliveryMessage(
                    message.ToEmail, message.ToName, message.Subject, message.HtmlBody, [], message.NotificationId), ct);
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
                    ? $"Email transport rejected the email (HTTP {(int)status})."
                    : "Email transport delivery failed.";
                var retry = context.DeliveryAttempt <= context.MaximumRetries;
                await RecordAsync("notification.delivery.failed", AuditOutcome.Failed, reason, CancellationToken.None);
                await RecordAsync(retry ? "notification.delivery.retry-scheduled" : "notification.delivery.abandoned",
                    retry ? AuditOutcome.RetryPending : AuditOutcome.Abandoned, reason, CancellationToken.None);
                throw;
            }
        }
    }
}
