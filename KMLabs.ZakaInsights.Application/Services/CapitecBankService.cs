using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class CapitecBankService : ICapitecBankService
    {
        private readonly IStatementImportService _statementImportService;
        private readonly ILogger<CapitecBankService> _logger;

        public CapitecBankService(
            IStatementImportService statementImportService,
            ILogger<CapitecBankService> logger)
        {
            _statementImportService = statementImportService;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Capitec PDF statement.");

            return _statementImportService.ImportAsync(
                StatementProvider.Capitec,
                CapitecStatementImportType.Pdf,
                stream,
                ct);
        }
    }
}
