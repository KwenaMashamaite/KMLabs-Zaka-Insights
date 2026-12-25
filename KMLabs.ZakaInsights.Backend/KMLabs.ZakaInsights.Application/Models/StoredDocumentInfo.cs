using KMLabs.ZakaInsights.DataAccess.Documents.Enums;

namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>
/// Describes a retained source document owned by the signed-in user.
/// </summary>
/// <param name="Id">The stored document identifier.</param>
/// <param name="DocumentType">The retained document type.</param>
/// <param name="FileName">The original customer-facing file name.</param>
/// <param name="ContentType">The stored document MIME type.</param>
/// <param name="Provider">The provider associated with the document.</param>
/// <param name="DocumentMonth">The month represented by the retained document.</param>
/// <param name="CreatedAtUtc">The UTC time at which the document was retained.</param>
/// <param name="PeriodStart">The imported statement start date, when linked statement metadata is available.</param>
/// <param name="PeriodEnd">The imported statement end date, when linked statement metadata is available.</param>
public sealed record StoredDocumentInfo(
    int Id,
    DocumentType DocumentType,
    string FileName,
    string ContentType,
    string Provider,
    DateTime DocumentMonth,
    DateTime CreatedAtUtc,
    DateTime? PeriodStart = null,
    DateTime? PeriodEnd = null)
{
    /// <summary>The linked account type, when a single account can be identified.</summary>
    public string? AccountType { get; init; }

    /// <summary>The last four digits of that account, when available.</summary>
    public string? AccountLastFour { get; init; }
}
