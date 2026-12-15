using System.Net;
using System.Net.Mail;
using KMLabs.Notifications.Options;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class GmailEmailTransport : IEmailTransport
    {
        private readonly IOptions<EmailDeliveryOptions> _email;
        private readonly IOptions<SmtpEmailOptions> _smtp;

        /// <summary>
        /// Creates a new Gmail email transport.
        /// </summary>
        /// <param name="email">The shared sender settings.</param>
        /// <param name="smtp">The Gmail SMTP connection settings.</param>
        public GmailEmailTransport(
            IOptions<EmailDeliveryOptions> email,
            IOptions<SmtpEmailOptions> smtp)
        {
            _email = email;
            _smtp = smtp;
        }

        /// <inheritdoc />
        public string DeliveryMethod => "smtp";

        /// <inheritdoc />
        public async Task SendAsync(EmailDeliveryMessage message, CancellationToken ct = default)
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(_email.Value.FromAddress, _email.Value.FromName),
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(new MailAddress(message.ToEmail, message.ToName));
            foreach (var attachment in message.Attachments)
                mail.Attachments.Add(new Attachment(new MemoryStream(attachment.Content, writable: false),
                    attachment.FileName, attachment.ContentType));

            var settings = _smtp.Value;
            using var client = new SmtpClient(settings.Host)
            {
                Port = settings.Port,
                EnableSsl = settings.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(settings.Username, settings.Password)
            };

            try
            {
                await client.SendMailAsync(mail, ct);
            }
            catch (SmtpException ex) when (message.NotificationId is not null)
            {
                // Keep the queue's existing SMTP troubleshooting message.
                throw new InvalidOperationException(
                    "Email could not be sent because SMTP authentication failed. For Gmail, use a Google app password and make sure two-step verification is enabled.", ex);
            }
        }
    }
}
