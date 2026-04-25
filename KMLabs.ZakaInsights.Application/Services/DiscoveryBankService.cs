using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly IDiscoveryPdfReader _reader;
        private readonly IDiscoveryStatementImporter _statementImporter;
        private readonly ILogger<DiscoveryBankService> _logger;

        public DiscoveryBankService(
            IDiscoveryPdfReader reader,
            IDiscoveryStatementImporter statementImporter,
            ILogger<DiscoveryBankService> logger)
        {
            _reader = reader;
            _statementImporter = statementImporter;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Validating Discovery statement format.");
            EnsureDiscoveryStatement(stream);
            ResetStream(stream);

            _logger.LogDebug("Discovery statement format validated.");
            return _statementImporter.ImportAsync(stream, ct);
        }

        private void EnsureDiscoveryStatement(Stream stream)
        {
            try
            {
                var lines = _reader.ReadLines(stream);
                var text = string.Join(" ", lines);

                var isDiscoveryStatement =
                    lines.Any(line =>
                        line.StartsWith("Discovery", StringComparison.OrdinalIgnoreCase)
                        && line.EndsWith("statement", StringComparison.OrdinalIgnoreCase))
                    && ContainsAll(
                        text,
                        "TAX INVOICE",
                        "Statement number",
                        "Statement date",
                        "Statement period",
                        "Your account summary",
                        "Transaction timeline",
                        "Discovery Bank Limited");

                if (!isDiscoveryStatement)
                {
                    throw new StatementImportValidationException("The uploaded PDF does not match the expected official Discovery statement format.");
                }
            }
            catch (StatementImportValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new StatementImportValidationException($"The uploaded file could not be read as a valid Discovery PDF statement. {ex.Message}");
            }
        }

        private static bool ContainsAll(string text, params string[] values)
        {
            return values.All(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        private static void ResetStream(Stream stream)
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }
        }
    }
}
