namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>The provider's reported debit or credit and resulting capital balance.</summary>
/// <param name="Id">The internal identifier.</param>
/// <param name="Sequence">The transaction's position in the provider's original statement sequence.</param>
/// <param name="Date">The transaction date reported by the provider.</param>
/// <param name="Description">The transaction description reported by the provider.</param>
/// <param name="Amount">The non-negative transaction amount, with direction specified separately.</param>
/// <param name="IsCredit">Whether the provider reports the transaction as a credit rather than a debit.</param>
/// <param name="Balance">The resulting reported capital balance; credit balances are represented as negative values.</param>
public sealed record ZInCarFinanceTransaction(int Id, int Sequence, DateTime Date, string Description, decimal Amount, bool IsCredit, decimal Balance);
