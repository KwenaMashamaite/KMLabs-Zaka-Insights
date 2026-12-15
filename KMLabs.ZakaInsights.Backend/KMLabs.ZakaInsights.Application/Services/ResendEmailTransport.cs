using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Models.Email;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class ResendEmailTransport : IEmailTransport
    {
        private readonly HttpClient _client;
        private readonly IOptions<EmailDeliveryOptions> _options;
        private readonly IOptions<ResendEmailOptions> _resend;

        /// <summary>
        /// Creates a new Resend email transport.
        /// </summary>
        /// <param name="client">The HTTP client configured for the Resend API.</param>
        /// <param name="options">The shared sender settings.</param>
        /// <param name="resend">The Resend API settings.</param>
        public ResendEmailTransport(
            HttpClient client,
            IOptions<EmailDeliveryOptions> options,
            IOptions<ResendEmailOptions> resend)
        {
            _client = client;
            _options = options;
            _resend = resend;
        }

        /// <inheritdoc />
        public string DeliveryMethod => "resend";

        /// <inheritdoc />
        public async Task SendAsync(EmailDeliveryMessage message, CancellationToken ct = default)
        {
            var settings = _options.Value;
            var sender = new MailAddress(settings.FromAddress, settings.FromName);
            var from = string.IsNullOrWhiteSpace(sender.DisplayName)
                ? sender.Address
                : $"{sender.DisplayName} <{sender.Address}>";
            using var request = new HttpRequestMessage(HttpMethod.Post, "emails");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _resend.Value.ResendApiKey);
            if (message.NotificationId is { } id && id != Guid.Empty)
                request.Headers.Add("Idempotency-Key", $"zakainsights-email/{id:D}");

            request.Content = JsonContent.Create(new ResendEmailRequest(
                from,
                [message.ToEmail],
                message.Subject,
                message.HtmlBody,
                message.Attachments.Count == 0 ? null : message.Attachments.Select(document =>
                    new ResendEmailAttachment(document.FileName, Convert.ToBase64String(document.Content), document.ContentType)).ToArray()));

            using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            // Provider response text can echo recipient addresses or private data; keep it out of logs.
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Resend rejected the email (HTTP {(int)response.StatusCode}).",
                    inner: null, response.StatusCode);
        }
    }
}
