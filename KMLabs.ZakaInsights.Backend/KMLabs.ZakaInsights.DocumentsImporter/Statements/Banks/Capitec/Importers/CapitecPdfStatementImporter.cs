using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Processing;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Importers
{
    internal class CapitecPdfStatementImporter : IStatementImporter
    {
        private readonly ICapitecPdfReader _reader;
        private readonly ICapitecPdfParser _parser;
        private readonly ICapitecStatementHandler _handler;

        public CapitecPdfStatementImporter(
            ICapitecPdfReader reader,
            ICapitecPdfParser parser,
            ICapitecStatementHandler handler)
        {
            _reader = reader;
            _parser = parser;
            _handler = handler;
        }

        public StatementProvider Provider => StatementProvider.Capitec;

        public Enum ImportType => CapitecStatementImportType.Pdf;

        public async Task ImportAsync(
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default)
        {
            EnsureCapitecStatement(stream);
            ResetStream(stream);

            var words = _reader.Read(stream);
            var rows = RowBuilder.BuildRows(words);
            var statement = _parser.Parse(rows);

            await _handler.HandleAsync(statement, userId, options, ct);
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
