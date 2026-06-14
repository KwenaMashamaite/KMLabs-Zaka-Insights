namespace KMLabs.ZakaInsights.StatementsImporter.Core.Models
{
    public sealed record StatementImportOptions(
        bool IsSavingsAccount,
        string? SavingsName,
        string? FileName = null);
}
