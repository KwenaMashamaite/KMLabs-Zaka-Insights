namespace KMLabs.ZakaInsights.DTOs.Banking.Common
{
    public sealed record BankAccountInfo(
        string AccountNumber,
        string AccountType,
        string Name,
        bool IsSavingsAccount = false,
        string? SavingsName = null);
}
