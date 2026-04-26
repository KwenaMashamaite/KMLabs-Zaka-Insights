namespace KMLabs.ZakaInsights.Web.Features.Documents.Models
{
    public sealed record StatementUploadFileResult(
        string FileName,
        bool Success,
        string Message);
}
