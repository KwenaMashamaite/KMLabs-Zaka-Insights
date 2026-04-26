using System.Net;
using System.Net.Mail;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
        {
            var host = GetRequiredString("Email:Smtp:Host");
            var fromAddress = GetRequiredString("Email:FromAddress");
            var fromName = GetRequiredString("Email:FromName");
            var username = GetRequiredString("Email:Smtp:Username");
            var password = GetRequiredString("Email:Smtp:Password");
            var port = GetRequiredValue<int>("Email:Smtp:Port");
            var enableSsl = GetRequiredValue<bool>("Email:Smtp:EnableSsl");

            _logger.LogInformation(
                "Sending email using SMTP host {Host}, port {Port}, SSL {EnableSsl}, username {Username}, password configured: {PasswordConfigured}.",
                host,
                port,
                enableSsl,
                username,
                password.Length > 0);

            using var mail = new MailMessage
            {
                From = new MailAddress(fromAddress, fromName),
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true
            };

            mail.To.Add(new MailAddress(message.ToEmail, message.ToName));

            using var client = new SmtpClient(host)
            {
                Port = port,
                EnableSsl = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password)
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
                    host,
                    client.Port,
                    username);

                throw new InvalidOperationException(
                    "Email could not be sent because SMTP authentication failed. For Gmail, use a Google app password and make sure two-step verification is enabled.",
                    ex);
            }
        }

        private string GetRequiredString(string key)
        {
            var value = _configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Required configuration value '{key}' is missing.");
            }

            return value.Trim();
        }

        private T GetRequiredValue<T>(string key)
            where T : struct
        {
            var value = _configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Required configuration value '{key}' is missing.");
            }

            return (T)Convert.ChangeType(value, typeof(T));
        }
    }
}
