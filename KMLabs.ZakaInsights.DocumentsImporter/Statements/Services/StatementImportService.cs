using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Services
{
    /// <inheritdoc />
    public class StatementImportService : IStatementImportService
    {
        private readonly IEnumerable<IStatementImporter> _importers;

        /// <summary>
        /// Creates a new statement import service.
        /// </summary>
        /// <param name="importers">The registered statement importers.</param>
        internal StatementImportService(IEnumerable<IStatementImporter> importers)
        {
            _importers = importers;
        }

        /// <inheritdoc />
        public Task ImportAsync(
            StatementProvider provider,
            Enum importType,
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default)
        {
            var importer = _importers.SingleOrDefault(x =>
                x.Provider == provider &&
                x.ImportType.Equals(importType));

            if (importer == null)
            {
                throw new InvalidOperationException($"No statement importer is registered for provider '{provider}' and import type '{importType}'.");
            }

            return importer.ImportAsync(stream, userId, options, ct);
        }
    }
}
