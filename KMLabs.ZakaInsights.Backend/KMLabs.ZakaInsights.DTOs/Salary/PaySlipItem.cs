namespace KMLabs.ZakaInsights.DTOs.Salary
{
    /// <summary>
    /// Represents a payslip line item.
    /// </summary>
    public sealed record PaySlipItem(
        int Id,
        string Name,
        string? Description,
        decimal Amount);
}
