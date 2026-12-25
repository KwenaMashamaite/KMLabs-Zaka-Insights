using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>A transaction as reported by the finance provider, not a bank ledger transaction.</summary>
public sealed class CarFinanceTransaction
{
    /// <summary>The internal identifier.</summary>
    public int Id { get; set; }

    /// <summary>The internal identifier of the associated finance statement.</summary>
    public int StatementId { get; set; }

    /// <summary>The finance statement to which the transaction belongs.</summary>
    public CarFinanceStatement Statement { get; set; } = null!;

    /// <summary>The transaction's position in the provider's original statement sequence.</summary>
    public int Sequence { get; set; }

    /// <summary>The transaction date reported by the provider.</summary>
    public DateTime Date { get; set; }

    /// <summary>The transaction description reported by the provider.</summary>
    [Encrypted]
    public string Description { get; set; } = string.Empty;

    /// <summary>The non-negative transaction amount, with direction specified separately.</summary>
    [Encrypted]
    public decimal Amount { get; set; }

    /// <summary>Whether the provider reports the transaction as a credit rather than a debit.</summary>
    public bool IsCredit { get; set; }

    /// <summary>The resulting reported capital balance; credit balances are represented as negative values.</summary>
    [Encrypted]
    public decimal Balance { get; set; }
}
