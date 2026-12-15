namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>
/// Represents a file attachment supplied to an email transport.
/// </summary>
/// <param name="FileName">The file name shown to the recipient.</param>
/// <param name="ContentType">The MIME type of the file.</param>
/// <param name="Content">The file contents.</param>
public sealed record EmailDeliveryAttachment(string FileName, string ContentType, byte[] Content);
