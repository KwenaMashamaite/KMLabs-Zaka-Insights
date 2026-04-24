using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec
{
    public class CapitecStatementImporter : IStatementImporter
    {
        private readonly CapitecPdfReader _reader;
        private readonly CapitecPdfParser _parser;
        private readonly CapitecStatementHandler _handler;

        public CapitecStatementImporter(
            CapitecPdfReader reader,
            CapitecPdfParser parser,
            CapitecStatementHandler handler)
        {
            _reader = reader;
            _parser = parser;
            _handler = handler;
        }

        public async Task ImportAsync(Stream stream, CancellationToken ct = default)
        {
            var words = _reader.Read(stream);
            var rows = RowBuilder.BuildRows(words);
            var data = _parser.Parse(rows);

            await _handler.HandleAsync(data, ct);
        }
    }
}
