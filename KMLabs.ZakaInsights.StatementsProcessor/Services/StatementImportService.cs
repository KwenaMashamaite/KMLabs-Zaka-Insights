using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;

namespace KMLabs.ZakaInsights.StatementsImporter.Services
{
    public class StatementImportService : IStatementImportService
    {
        private readonly IEnumerable<IStatementImporter> _importers;

        internal StatementImportService(IEnumerable<IStatementImporter> importers)
        {
            _importers = importers;
        }

        public Task ImportAsync(
            StatementProvider provider,
            Enum importType,
            Stream stream,
            string userId,
            CancellationToken ct = default)
        {
            var importer = _importers.SingleOrDefault(x =>
                x.Provider == provider &&
                x.ImportType.Equals(importType));

            if (importer == null)
            {
                throw new InvalidOperationException($"No statement importer is registered for provider '{provider}' and import type '{importType}'.");
            }

            return importer.ImportAsync(stream, userId, ct);
        }
    }
}
