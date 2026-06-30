using KMLabs.Queueing.Interfaces;
using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.Notifications.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.Notifications.Services
{
    public sealed class QueuedEmailSender : IEmailSender
    {
        private readonly IMessageQueuePublisher _publisher;
        private readonly EmailQueueOptions _options;
        private readonly ILogger<QueuedEmailSender> _logger;

        public QueuedEmailSender(
            IMessageQueuePublisher publisher,
            IOptions<EmailQueueOptions> options,
            ILogger<QueuedEmailSender> logger)
        {
            _publisher = publisher;
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
        {
            await _publisher.PublishAsync(_options.QueueName, message, ct);

            _logger.LogInformation(
                "Queued email to {ToEmail} on RabbitMQ queue {QueueName}.",
                message.ToEmail,
                _options.QueueName);
        }
    }
}
