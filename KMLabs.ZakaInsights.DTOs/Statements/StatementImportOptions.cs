namespace KMLabs.ZakaInsights.DTOs.Statements
{
    public sealed record StatementImportOptions(
        bool IsSavingsAccount,
        string? SavingsName);
}
