namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>The provider's reported debit or credit and resulting capital balance.</summary>
public sealed record ZInCarFinanceTransaction(int Id, int Sequence, DateTime Date, string Description, decimal Amount, bool IsCredit, decimal Balance);
