using System.Net;
using System.Net.Mail;
using KMLabs.ZakaInsights.Application.Interfaces;

namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed class SmtpEmailSender : IAuthEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendVerificationCodeAsync(string email, string name, string code, CancellationToken ct)
        {
            var host = GetRequiredString("Email:Smtp:Host");
            var fromAddress = GetRequiredString("Email:FromAddress");
            var fromName = GetRequiredString("Email:FromName");
            var username = GetRequiredString("Email:Smtp:Username");
            var password = GetRequiredString("Email:Smtp:Password");
            var port = GetRequiredValue<int>("Email:Smtp:Port");
            var enableSsl = GetRequiredValue<bool>("Email:Smtp:EnableSsl");

            _logger.LogInformation(
                "Sending verification email using SMTP host {Host}, port {Port}, SSL {EnableSsl}, username {Username}, password configured: {PasswordConfigured}.",
                host,
                port,
                enableSsl,
                username,
                password.Length > 0);

            using var message = new MailMessage
            {
                From = new MailAddress(fromAddress, fromName),
                Subject = "Verify your ZakaInsights account",
                Body = BuildVerificationTemplate(name, code),
                IsBodyHtml = true
            };

            message.To.Add(email);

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
                await client.SendMailAsync(message, ct);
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
                    "Verification email could not be sent because SMTP authentication failed. For Gmail, use a Google app password and make sure two-step verification is enabled.",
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
            return _configuration.GetValue<T?>(key)
                ?? throw new InvalidOperationException($"Required configuration value '{key}' is missing.");
        }

        private static string BuildVerificationTemplate(string name, string code)
        {
            return $$"""
                <!doctype html>
                <html>
                <body style="margin:0;background:#f6f6f6;font-family:Arial,sans-serif;color:#050505;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="padding:32px 16px;">
                        <tr>
                            <td align="center">
                                <table role="presentation" width="100%" style="max-width:560px;background:#ffffff;border:1px solid #050505;border-radius:18px;box-shadow:14px 14px 0 #050505;">
                                    <tr>
                                        <td style="padding:32px;">
                                            <div style="font-size:14px;letter-spacing:3px;text-transform:uppercase;font-weight:700;">ZakaInsights</div>
                                            <h1 style="margin:28px 0 12px;font-size:32px;line-height:1.05;">Verify your email.</h1>
                                            <p style="margin:0 0 24px;font-size:16px;line-height:1.6;">Hi {{WebUtility.HtmlEncode(name)}}, use this code to finish setting up your account.</p>
                                            <div style="display:inline-block;padding:16px 22px;border:2px solid #050505;border-radius:12px;font-size:30px;letter-spacing:8px;font-weight:800;">{{code}}</div>
                                            <p style="margin:24px 0 0;font-size:13px;line-height:1.5;color:#555;">This code expires shortly. If you did not request this, you can ignore this email.</p>
                                        </td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;
        }
    }
}
