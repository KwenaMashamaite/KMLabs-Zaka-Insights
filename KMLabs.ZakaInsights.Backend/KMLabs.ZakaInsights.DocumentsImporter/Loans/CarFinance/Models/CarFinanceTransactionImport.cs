namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;

/// <summary>A provider-reported finance transaction; debits and credits are kept distinct from bank cash flow.</summary>
public sealed record CarFinanceTransactionImport(DateTime Date, string Description, decimal Amount, bool IsCredit, decimal Balance);
