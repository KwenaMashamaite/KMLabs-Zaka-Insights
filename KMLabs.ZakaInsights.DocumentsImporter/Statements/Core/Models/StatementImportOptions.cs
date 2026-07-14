namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models
{
    public sealed record StatementImportOptions(
        bool IsSavingsAccount,
        string? SavingsName,
        string? FileName = null);
}
