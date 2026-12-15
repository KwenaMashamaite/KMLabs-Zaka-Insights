using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json.Serialization;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Delivers ZakaInsights email over Resend's HTTPS API.</summary>
public sealed class ResendEmailSender(HttpClient client, IOptions<EmailDeliveryOptions> options) : IBudgetDocumentEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default) =>
        SendAsync(message.ToEmail, message.Subject, message.HtmlBody, [], message.NotificationId, ct);

    public Task SendAsync(string email, string name, string subject, string htmlBody,
        IReadOnlyCollection<GeneratedDocument> documents, CancellationToken ct = default) =>
        SendAsync(email, subject, htmlBody, documents, null, ct);

    private async Task SendAsync(string email, string subject, string htmlBody,
        IReadOnlyCollection<GeneratedDocument> documents, Guid? notificationId, CancellationToken ct)
    {
        var settings = options.Value;
        var sender = new MailAddress(settings.FromAddress, settings.FromName);
        var from = string.IsNullOrWhiteSpace(sender.DisplayName)
            ? sender.Address
            : $"{sender.DisplayName} <{sender.Address}>";
        using var request = new HttpRequestMessage(HttpMethod.Post, "emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ResendApiKey);
        if (notificationId is { } id && id != Guid.Empty)
            request.Headers.Add("Idempotency-Key", $"zakainsights-email/{id:D}");

        request.Content = JsonContent.Create(new SendEmailRequest(
            from,
            [email],
            subject,
            htmlBody,
            documents.Count == 0 ? null : documents.Select(document =>
                new EmailAttachment(document.FileName, Convert.ToBase64String(document.Content), document.ContentType)).ToArray()));

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        // Provider response text can echo recipient addresses or private data; keep it out of logs.
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Resend rejected the email (HTTP {(int)response.StatusCode}).",
                inner: null, response.StatusCode);
    }

    private sealed record SendEmailRequest(
        string From,
        IReadOnlyList<string> To,
        string Subject,
        string Html,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<EmailAttachment>? Attachments);

    private sealed record EmailAttachment(
        string Filename,
        string Content,
        [property: JsonPropertyName("content_type")] string ContentType);
}
