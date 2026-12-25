namespace KMLabs.ZakaInsights.DTOs.Documents;

/// <summary>
/// Describes a document available to the signed-in user.
/// </summary>
/// <param name="Id">The identifier used to request the document.</param>
/// <param name="Name">The display name of the document.</param>
/// <param name="Description">A short description of the document period.</param>
/// <param name="FileName">The suggested file name.</param>
/// <param name="ContentType">The MIME type of the document.</param>
/// <param name="PeriodStart">The first date covered by the document.</param>
/// <param name="PeriodEnd">The last date covered by the document.</param>
/// <param name="Kind">The customer-facing document category.</param>
/// <param name="IsStored">Whether the identifier refers to a retained source document.</param>
public sealed record GeneratedDocumentInfo(
    string Id,
    string Name,
    string Description,
    string FileName,
    string ContentType,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    DocumentKind Kind = DocumentKind.Budget,
    bool IsStored = false)
{
    /// <summary>The represented month of a retained document, independent of its date range.</summary>
    public DateTime? DocumentMonth { get; init; }

    /// <summary>The retained document provider.</summary>
    public string? Provider { get; init; }

    /// <summary>The linked account type, if known.</summary>
    public string? AccountType { get; init; }

    /// <summary>The last four digits of the linked account, if known.</summary>
    public string? AccountLastFour { get; init; }
}
