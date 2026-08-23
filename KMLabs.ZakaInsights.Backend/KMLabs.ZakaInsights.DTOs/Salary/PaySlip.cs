namespace KMLabs.ZakaInsights.DTOs.Salary
{
    /// <summary>
    /// Represents an imported payslip.
    /// </summary>
    public sealed record PaySlip(
        int Id,
        string Provider,
        DateTime SalaryMonth,
        decimal CostToCompany,
        decimal GrossPay,
        decimal TotalDeductions,
        decimal NettPay,
        DateTime UploadedAtUtc,
        int? DocumentId,
        IReadOnlyList<PaySlipItem> CostToCompanyItems,
        IReadOnlyList<PaySlipItem> Earnings,
        IReadOnlyList<PaySlipItem> Deductions);
}
