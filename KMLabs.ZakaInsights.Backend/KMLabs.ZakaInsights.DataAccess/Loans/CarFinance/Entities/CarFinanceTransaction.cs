using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>A transaction as reported by the finance provider, not a bank ledger transaction.</summary>
public sealed class CarFinanceTransaction
{
    public int Id { get; set; }
    public int StatementId { get; set; }
    public CarFinanceStatement Statement { get; set; } = null!;
    public int Sequence { get; set; }
    public DateTime Date { get; set; }
    [Encrypted]
    public string Description { get; set; } = string.Empty;
    [Encrypted]
    public decimal Amount { get; set; }
    public bool IsCredit { get; set; }
    [Encrypted]
    public decimal Balance { get; set; }
}
