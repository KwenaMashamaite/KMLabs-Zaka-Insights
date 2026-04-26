using System.Net;
using System.Net.Mail;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly EmailOptions _options;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Sending email using SMTP host {Host}, port {Port}, SSL {EnableSsl}, username {Username}, password configured: {PasswordConfigured}.",
                _options.Smtp.Host,
                _options.Smtp.Port,
                _options.Smtp.EnableSsl,
                _options.Smtp.Username,
                _options.Smtp.Password.Length > 0);

            using var mail = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName),
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true
            };

            mail.To.Add(new MailAddress(message.ToEmail, message.ToName));

            using var client = new SmtpClient(_options.Smtp.Host)
            {
                Port = _options.Smtp.Port,
                EnableSsl = _options.Smtp.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.Smtp.Username, _options.Smtp.Password)
            };

            try
            {
                await client.SendMailAsync(mail, ct);
            }
            catch (SmtpException ex)
            {
                _logger.LogError(
                    ex,
                    "SMTP authentication failed for host {Host}, port {Port}, username {Username}.",
                    _options.Smtp.Host,
                    client.Port,
                    _options.Smtp.Username);

                throw new InvalidOperationException(
                    "Email could not be sent because SMTP authentication failed. For Gmail, use a Google app password and make sure two-step verification is enabled.",
                    ex);
            }
        }
    }
}
