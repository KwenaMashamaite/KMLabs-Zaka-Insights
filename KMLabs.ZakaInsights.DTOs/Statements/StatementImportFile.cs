namespace KMLabs.ZakaInsights.DTOs.Statements
{
    public sealed record StatementImportFile(
        string FileName,
        Func<Stream> OpenReadStream,
        StatementImportOptions? Options = null);
}
