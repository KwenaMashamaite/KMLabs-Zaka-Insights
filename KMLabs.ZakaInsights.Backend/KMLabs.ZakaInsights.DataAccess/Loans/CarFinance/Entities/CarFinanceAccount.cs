namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>One owner-specific vehicle finance agreement.</summary>
public sealed class CarFinanceAccount
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public ICollection<CarFinanceStatement> Statements { get; set; } = [];
}
