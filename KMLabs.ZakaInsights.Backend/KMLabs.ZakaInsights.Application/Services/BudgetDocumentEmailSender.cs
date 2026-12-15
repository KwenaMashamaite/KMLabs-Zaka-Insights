using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetDocumentEmailSender : IBudgetDocumentEmailSender
    {
        private readonly IEmailTransport _transport;
        private readonly ILogger<BudgetDocumentEmailSender> _logger;

        /// <summary>
        /// Creates a new budget document email sender.
        /// </summary>
        /// <param name="transport">The configured transport used to deliver the message.</param>
        /// <param name="logger">The logger used for delivery diagnostics.</param>
        public BudgetDocumentEmailSender(
            IEmailTransport transport,
            ILogger<BudgetDocumentEmailSender> logger)
        {
            _transport = transport;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task SendAsync(
            string email,
            string name,
            string subject,
            string htmlBody,
            IReadOnlyCollection<GeneratedDocument> documents,
            CancellationToken ct = default)
        {
            var attachments = documents.Select(document =>
                new EmailDeliveryAttachment(document.FileName, document.ContentType, document.Content)).ToArray();
            await _transport.SendAsync(new EmailDeliveryMessage(email, name, subject, htmlBody, attachments), ct);
            _logger.LogInformation("Delivered {DocumentCount} budget document(s) by email.", documents.Count);
        }
    }
}
