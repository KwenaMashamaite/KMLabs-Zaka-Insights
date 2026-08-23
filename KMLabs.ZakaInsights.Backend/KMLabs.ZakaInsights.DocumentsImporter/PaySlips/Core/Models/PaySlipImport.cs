namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Models
{
    /// <summary>
    /// Represents the payslip data parsed from a provider document.
    /// </summary>
    public sealed record PaySlipImport(
        DateTime SalaryMonth,
        decimal CostToCompany,
        IReadOnlyList<PaySlipImportItem> CostToCompanyItems,
        IReadOnlyList<PaySlipImportItem> Earnings,
        IReadOnlyList<PaySlipImportItem> Deductions,
        decimal GrossPay,
        decimal TotalDeductions,
        decimal NettPay);
}
