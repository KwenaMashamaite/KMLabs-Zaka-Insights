using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Persistance
{
    public interface ICapitecStatementHandler
    {
        Task HandleAsync(
            Statement statement,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default);
    }
}
