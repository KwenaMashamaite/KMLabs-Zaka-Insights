using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Models.Pdf;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance
{
    public interface ICapitecStatementHandler
    {
        Task HandleAsync(Statement statement, string userId, CancellationToken ct = default);
    }
}
