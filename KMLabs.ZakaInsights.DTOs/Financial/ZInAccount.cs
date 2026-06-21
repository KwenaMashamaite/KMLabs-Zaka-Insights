namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInAccount(
        string Provider,
        string AccountNumber,
        string AccountType,
        string Name,
        bool IsSavingsAccount,
        string? SavingsName);
}
