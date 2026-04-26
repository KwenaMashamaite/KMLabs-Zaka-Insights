namespace KMLabs.ZakaInsights.Web.Features.Documents.Models
{
    public sealed record StatementUploadResult(
        bool Success,
        string Message,
        IReadOnlyList<StatementUploadFileResult> Files);
}
