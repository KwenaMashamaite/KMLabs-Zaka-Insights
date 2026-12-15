using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class BudgetDocumentEmailSender(
    IEmailTransport transport, ILogger<BudgetDocumentEmailSender> logger) : IBudgetDocumentEmailSender
{
    public async Task SendAsync(
        string email, string name, string subject, string htmlBody,
        IReadOnlyCollection<GeneratedDocument> documents, CancellationToken ct = default)
    {
        var attachments = documents.Select(document =>
            new EmailDeliveryAttachment(document.FileName, document.ContentType, document.Content)).ToArray();
        await transport.SendAsync(new EmailDeliveryMessage(email, name, subject, htmlBody, attachments), ct);
        logger.LogInformation("Delivered {DocumentCount} budget document(s) by email.", documents.Count);
    }
}
