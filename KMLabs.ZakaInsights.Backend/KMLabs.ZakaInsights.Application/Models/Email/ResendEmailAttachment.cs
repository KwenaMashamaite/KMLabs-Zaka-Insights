using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Application.Models.Email;

/// <summary>
/// Represents a file attachment in a Resend email payload.
/// </summary>
/// <param name="Filename">The file name shown to the recipient.</param>
/// <param name="Content">The base64-encoded file contents.</param>
/// <param name="ContentType">The MIME type of the file.</param>
internal sealed record ResendEmailAttachment(
    string Filename,
    string Content,
    [property: JsonPropertyName("content_type")] string ContentType);
