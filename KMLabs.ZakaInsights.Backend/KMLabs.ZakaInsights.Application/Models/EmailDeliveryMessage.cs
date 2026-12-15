namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>
/// Represents a prepared email to deliver through the configured transport.
/// </summary>
/// <param name="ToEmail">The recipient email address.</param>
/// <param name="ToName">The recipient display name.</param>
/// <param name="Subject">The email subject.</param>
/// <param name="HtmlBody">The rendered HTML body.</param>
/// <param name="Attachments">The files to include in the email.</param>
/// <param name="NotificationId">The stable queued notification identifier, when available.</param>
public sealed record EmailDeliveryMessage(
    string ToEmail,
    string ToName,
    string Subject,
    string HtmlBody,
    IReadOnlyCollection<EmailDeliveryAttachment> Attachments,
    Guid? NotificationId = null);
