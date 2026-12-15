namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>An email ready for delivery through any configured transport.</summary>
public sealed record EmailDeliveryMessage(
    string ToEmail, string ToName, string Subject, string HtmlBody,
    IReadOnlyCollection<EmailDeliveryAttachment> Attachments, Guid? NotificationId = null);

/// <summary>Content and metadata supplied by the application for a file attachment.</summary>
public sealed record EmailDeliveryAttachment(string FileName, string ContentType, byte[] Content);
