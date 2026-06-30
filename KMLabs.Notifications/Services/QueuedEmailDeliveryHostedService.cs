using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Options;
using KMLabs.Notifications.Models;
using KMLabs.Notifications.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.Notifications.Services
{
    public sealed class QueuedEmailDeliveryHostedService : BackgroundService
    {
        private readonly IMessageQueueConsumer _consumer;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly EmailQueueOptions _options;
        private readonly ILogger<QueuedEmailDeliveryHostedService> _logger;
        private IAsyncDisposable? _consumerRegistration;

        public QueuedEmailDeliveryHostedService(
            IMessageQueueConsumer consumer,
            IServiceScopeFactory scopeFactory,
            IOptions<EmailQueueOptions> options,
            ILogger<QueuedEmailDeliveryHostedService> logger)
        {
            _consumer = consumer;
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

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
                    _consumerRegistration = await _consumer.ConsumeAsync<EmailMessage>(
                        _options.QueueName,
                        SendEmailAsync,
                        retryOptions,
                        stoppingToken);

                    _logger.LogInformation(
                        "Email queue consumer started for {QueueName}.",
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
                        "Email queue consumer for {QueueName} failed to start or stopped unexpectedly. Retrying in {RetryDelay}.",
                        _options.QueueName,
                        retryOptions.RetryDelay);

                    await DisposeConsumerAsync();
                    await Task.Delay(retryOptions.RetryDelay, stoppingToken);
                }
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await DisposeConsumerAsync();
            await base.StopAsync(cancellationToken);
        }

        private async Task SendEmailAsync(EmailMessage message, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<SmtpEmailSender>();

            _logger.LogInformation(
                "Sending queued email to {ToEmail}.",
                message.ToEmail);

            await sender.SendAsync(message, ct);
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
}
