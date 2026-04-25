using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery;

namespace KMLabs.ZakaInsights.Application.Services
{
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly DiscoveryStatementImporter _statementImporter;

        public DiscoveryBankService(DiscoveryStatementImporter statementImporter)
        {
            _statementImporter = statementImporter;
        }

        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            return _statementImporter.ImportAsync(stream);
        }
    }
}
