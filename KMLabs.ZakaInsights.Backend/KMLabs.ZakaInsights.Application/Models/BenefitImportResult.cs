namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>
/// Identifies an imported benefit statement and its provider-reported month.
/// </summary>
/// <param name="StatementId">The provider statement identifier.</param>
/// <param name="StatementMonth">The month represented by the statement.</param>
public sealed record BenefitImportResult(int StatementId, DateTime StatementMonth);
