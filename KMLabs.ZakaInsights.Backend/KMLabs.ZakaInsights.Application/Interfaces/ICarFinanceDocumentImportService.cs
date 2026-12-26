namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>Defines the authenticated car finance statement import and optional document retention operation.</summary>
public interface ICarFinanceDocumentImportService
{
    /// <summary>Imports a supported car finance statement for the authenticated user.</summary>
    /// <param name="content">The PDF content stream.</param>
    /// <param name="provider">The supported finance provider identifier.</param>
    /// <param name="fileName">The original uploaded file name.</param>
    /// <param name="contentType">The submitted content type, if supplied.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A task representing completion of the import and any enabled file retention.</returns>
    /// <remarks>A document password is required regardless of retention. Structured statement data is persisted independently of the PDF. If retention is enabled, the protected PDF is linked to the statement; an identical retry does not create another statement.</remarks>
    /// <exception cref="KMLabs.ZakaInsights.Application.Exceptions.DocumentPasswordRequiredException">No document password has been configured.</exception>
    /// <exception cref="KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions.StatementImportValidationException">The provider or statement is unsupported, invalid or conflicts with an existing statement.</exception>
    Task ImportAsync(Stream content, string provider, string fileName, string? contentType, CancellationToken ct = default);
}
