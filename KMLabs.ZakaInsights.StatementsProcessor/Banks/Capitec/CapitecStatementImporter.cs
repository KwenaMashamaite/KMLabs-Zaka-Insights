using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec
{
    public class CapitecStatementImporter : ICapitecStatementImporter
    {
        private readonly ICapitecPdfReader _reader;
        private readonly ICapitecPdfParser _parser;
        private readonly ICapitecStatementHandler _handler;

        public CapitecStatementImporter(
            ICapitecPdfReader reader,
            ICapitecPdfParser parser,
            ICapitecStatementHandler handler)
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
