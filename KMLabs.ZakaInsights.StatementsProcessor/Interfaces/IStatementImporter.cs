using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;

namespace KMLabs.ZakaInsights.StatementsImporter.Interfaces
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
        /// <param name="ct">A token used to cancel the import.</param>
        Task ImportAsync(Stream stream, CancellationToken ct = default);
    }
}
