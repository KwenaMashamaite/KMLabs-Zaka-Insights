namespace KMLabs.ZakaInsights.DTOs.Statements
{
    public sealed record StatementImportBatchResult(
        int TotalCount,
        int ImportedCount,
        int FailedCount,
        IReadOnlyList<StatementImportFileResult> Files);
}
