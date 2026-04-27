namespace KMLabs.ZakaInsights.DTOs.Statements
{
    public sealed record StatementImportFileResult(
        string FileName,
        bool Success,
        string Message);
}
