namespace KMLabs.ZakaInsights.Web.Features.Documents.Models;

/// <summary>
/// Describes a benefit available through the document upload workflow.
/// </summary>
/// <param name="Id">The benefit identifier sent to the API.</param>
/// <param name="Name">The customer-facing benefit name.</param>
/// <param name="Providers">The providers that can issue statements for the benefit.</param>
public sealed record BenefitUploadOption(
    string Id,
    string Name,
    IReadOnlyList<StatementProviderOption> Providers);
