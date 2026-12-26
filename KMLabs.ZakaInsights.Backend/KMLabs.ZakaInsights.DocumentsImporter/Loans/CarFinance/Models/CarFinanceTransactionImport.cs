namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;

/// <summary>A provider-reported finance transaction; debits and credits are kept distinct from bank cash flow.</summary>
/// <param name="Date">The transaction date reported by the provider.</param>
/// <param name="Description">The transaction description reported by the provider.</param>
/// <param name="Amount">The non-negative transaction amount, with direction specified separately.</param>
/// <param name="IsCredit">Whether the provider reports the transaction as a credit rather than a debit.</param>
/// <param name="Balance">The resulting reported capital balance; credit balances are represented as negative values.</param>
public sealed record CarFinanceTransactionImport(DateTime Date, string Description, decimal Amount, bool IsCredit, decimal Balance);
