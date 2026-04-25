using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly DiscoveryPdfReader _reader;
        private readonly DiscoveryStatementImporter _statementImporter;

        public DiscoveryBankService(DiscoveryPdfReader reader, DiscoveryStatementImporter statementImporter)
        {
            _reader = reader;
            _statementImporter = statementImporter;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            EnsureDiscoveryStatement(stream);
            ResetStream(stream);

            return _statementImporter.ImportAsync(stream);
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
