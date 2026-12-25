namespace KMLabs.ZakaInsights.Application.Interfaces;

public interface ICarFinanceDocumentImportService
{
    Task ImportAsync(Stream content, string provider, string fileName, string? contentType, CancellationToken ct = default);
}
