namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Models
{
    /// <summary>
    /// Represents a row extracted from a Sage payslip.
    /// </summary>
    internal sealed record SagePaySlipRow(
        string Text,
        string? CostToCompanyDescription,
        string? CostToCompanyAmount,
        string? EarningDescription,
        string? EarningAmount,
        string? DeductionDescription,
        string? DeductionAmount);
}
