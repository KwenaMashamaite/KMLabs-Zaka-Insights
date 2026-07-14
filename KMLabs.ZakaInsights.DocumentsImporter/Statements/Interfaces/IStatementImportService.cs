using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces
{
    /// <summary>
    /// Imports bank statements by selecting the importer that matches the requested provider and import type.
    /// </summary>
    public interface IStatementImportService
    {
        /// <summary>
        /// Imports a statement from the supplied stream for the requested provider and import type.
        /// </summary>
        /// <param name="provider">The statement provider to import for.</param>
        /// <param name="importType">The provider-supported statement import type.</param>
        /// <param name="stream">The statement file content.</param>
        /// <param name="userId">The owner of the imported statement.</param>
        /// <param name="options">Optional import choices supplied by the user.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        Task ImportAsync(
            StatementProvider provider,
            Enum importType,
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default);
    }
}
