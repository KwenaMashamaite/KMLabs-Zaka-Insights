using System.Net;
using System.Net.Mail;
using KMLabs.Notifications.Options;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetDocumentEmailSender : IBudgetDocumentEmailSender
    {
        private readonly EmailOptions _options;
        private readonly ILogger<BudgetDocumentEmailSender> _logger;

        /// <summary>
        /// Creates a new budget document email sender.
        /// </summary>
        /// <param name="options">The configured email delivery settings.</param>
        /// <param name="logger">The logger used for delivery diagnostics.</param>
        public BudgetDocumentEmailSender(
            IOptions<EmailOptions> options,
            ILogger<BudgetDocumentEmailSender> logger)
        {
            _options = options.Value;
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
            using var message = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(email, name));
            foreach (var document in documents)
            {
                var attachmentContent = new MemoryStream(document.Content, writable: false);
                message.Attachments.Add(new Attachment(
                    attachmentContent,
                    document.FileName,
                    document.ContentType));
            }

            using var client = new SmtpClient(_options.Smtp.Host)
            {
                Port = _options.Smtp.Port,
                EnableSsl = _options.Smtp.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    _options.Smtp.Username,
                    _options.Smtp.Password)
            };

            await client.SendMailAsync(message, ct);
            _logger.LogInformation(
                "Delivered {DocumentCount} budget document(s) to user email {Email}.",
                documents.Count,
                email);
        }
    }
}
