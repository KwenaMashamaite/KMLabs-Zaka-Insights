namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>A finance agreement and latest statement, with a masked account reference.</summary>
public sealed record ZInCarFinanceAccount(
    int Id, string Provider, string MaskedAccountNumber, ZInCarFinanceStatement LatestStatement);
