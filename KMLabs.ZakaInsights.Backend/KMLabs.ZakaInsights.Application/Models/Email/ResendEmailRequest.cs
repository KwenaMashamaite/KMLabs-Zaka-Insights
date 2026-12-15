using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Application.Models.Email;

/// <summary>
/// Represents the email payload submitted to the Resend API.
/// </summary>
/// <param name="From">The formatted sender address.</param>
/// <param name="To">The recipient email addresses.</param>
/// <param name="Subject">The email subject.</param>
/// <param name="Html">The rendered HTML body.</param>
/// <param name="Attachments">The optional attachments encoded for delivery.</param>
internal sealed record ResendEmailRequest(
    string From,
    IReadOnlyList<string> To,
    string Subject,
    string Html,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ResendEmailAttachment>? Attachments);
