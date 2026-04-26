namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record StatementImportBatchResult(
        int TotalCount,
        int ImportedCount,
        int FailedCount,
        IReadOnlyList<StatementImportFileResult> Files);
}
