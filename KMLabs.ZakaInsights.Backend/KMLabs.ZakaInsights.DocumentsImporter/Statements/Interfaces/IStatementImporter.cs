using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces
{
    /// <summary>
    /// Imports statements for a specific provider and provider-supported import type.
    /// </summary>
    internal interface IStatementImporter
    {
        /// <summary>
        /// Gets the provider supported by the importer.
        /// </summary>
        StatementProvider Provider { get; }

        /// <summary>
        /// Gets the provider-specific import type supported by the importer.
        /// </summary>
        Enum ImportType { get; }

        /// <summary>
        /// Imports a statement from the supplied stream.
        /// </summary>
        /// <param name="stream">The statement file content.</param>
        /// <param name="userId">The owner of the imported statement.</param>
        /// <param name="options">Optional import choices supplied by the user.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        Task ImportAsync(
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default);
    }
}
