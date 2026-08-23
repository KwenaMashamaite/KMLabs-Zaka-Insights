namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Models
{
    /// <summary>
    /// Represents a parsed payslip line item.
    /// </summary>
    public sealed record PaySlipImportItem(string Name, decimal Amount);
}
