namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record SavingsAccountInfo(
        string Provider,
        string AccountNumber,
        string AccountType,
        string AccountName,
        string DisplayName,
        decimal CurrentBalance);
}
