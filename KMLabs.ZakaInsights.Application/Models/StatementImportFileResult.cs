namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record StatementImportFileResult(
        string FileName,
        bool Success,
        string Message);
}
