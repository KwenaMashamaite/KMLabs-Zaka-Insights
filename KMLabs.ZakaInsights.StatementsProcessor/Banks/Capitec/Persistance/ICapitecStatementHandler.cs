using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance
{
    public interface ICapitecStatementHandler
    {
        Task HandleAsync(Statement statement, CancellationToken ct = default);
    }
}
