namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record StatementImportFile(
        string FileName,
        Func<Stream> OpenReadStream);
}
