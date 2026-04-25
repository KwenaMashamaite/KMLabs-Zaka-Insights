using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;

namespace KMLabs.ZakaInsights.Application.Services
{
    public class CapitecBankService : ICapitecBankService
    {
        private readonly IStatementImporter _statementImporter;

        public CapitecBankService(IStatementImporter statementImporter)
        {
            _statementImporter = statementImporter;
        }

        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            return _statementImporter.ImportAsync(stream, ct);
        }
    }
}
