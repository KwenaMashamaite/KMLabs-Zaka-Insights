namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>A finance agreement and latest statement, with a masked account reference.</summary>
/// <param name="Id">The internal identifier.</param>
/// <param name="Provider">The stable identifier of the finance provider.</param>
/// <param name="MaskedAccountNumber">The masked provider account reference suitable for customer-facing display.</param>
/// <param name="LatestStatement">The latest statement snapshot, ordered by statement period end and issue date.</param>
public sealed record ZInCarFinanceAccount(
    int Id, string Provider, string MaskedAccountNumber, ZInCarFinanceStatement LatestStatement);
