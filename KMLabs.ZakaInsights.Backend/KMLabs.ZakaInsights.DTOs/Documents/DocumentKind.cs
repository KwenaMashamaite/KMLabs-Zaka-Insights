namespace KMLabs.ZakaInsights.DTOs.Documents;

/// <summary>
/// Identifies a customer-facing document category.
/// </summary>
public enum DocumentKind
{
    /// <summary>
    /// A generated budget report.
    /// </summary>
    Budget = 1,

    /// <summary>
    /// An imported payslip.
    /// </summary>
    PaySlip = 2,

    /// <summary>
    /// An imported bank statement.
    /// </summary>
    Statement = 3,

    /// <summary>An imported vehicle finance statement.</summary>
    CarFinanceStatement = 4
}
