using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly IStatementImportService _statementImportService;
        private readonly ILogger<DiscoveryBankService> _logger;

        public DiscoveryBankService(
            IStatementImportService statementImportService,
            ILogger<DiscoveryBankService> logger)
        {
            _statementImportService = statementImportService;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Discovery PDF statement.");

            return _statementImportService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Pdf,
                stream,
                ct);
        }
    }
}
