using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class CapitecBankService : ICapitecBankService
    {
        private readonly ICapitecPdfReader _reader;
        private readonly ICapitecStatementImporter _statementImporter;
        private readonly ILogger<CapitecBankService> _logger;

        public CapitecBankService(
            ICapitecPdfReader reader,
            ICapitecStatementImporter statementImporter,
            ILogger<CapitecBankService> logger)
        {
            _reader = reader;
            _statementImporter = statementImporter;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Validating Capitec statement format.");
            EnsureCapitecStatement(stream);
            ResetStream(stream);

            _logger.LogDebug("Capitec statement format validated.");
            return _statementImporter.ImportAsync(stream, ct);
        }

        private void EnsureCapitecStatement(Stream stream)
        {
            try
            {
                var words = _reader.Read(stream);
                var text = string.Join(" ", words.Select(word => word.Text));

                if (!ContainsAll(
                    text,
                    "Capitec Bank Limited",
                    "ClientCare@capitecbank.co.za",
                    "Unique Document No.",
                    "Statement Information",
                    "Tax Invoice",
                    "Transaction History"))
                {
                    throw new StatementImportValidationException("The uploaded PDF does not match the expected official Capitec statement format.");
                }

                if (!ContainsAny(text, "Main Account Statement", "Credit Card Transaction History", "Credit Account Transaction History"))
                {
                    throw new StatementImportValidationException("The uploaded PDF is missing the expected Capitec account statement section.");
                }
            }
            catch (StatementImportValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new StatementImportValidationException($"The uploaded file could not be read as a valid Capitec PDF statement. {ex.Message}");
            }
        }

        private static bool ContainsAll(string text, params string[] values)
        {
            return values.All(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        private static bool ContainsAny(string text, params string[] values)
        {
            return values.Any(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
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
