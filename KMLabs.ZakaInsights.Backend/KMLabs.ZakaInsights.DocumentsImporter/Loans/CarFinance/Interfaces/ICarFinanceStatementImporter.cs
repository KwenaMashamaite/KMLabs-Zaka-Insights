namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;

/// <summary>Imports a supported provider statement for a specific owner and returns the persisted statement identifier.</summary>
public interface ICarFinanceStatementImporter
{
    /// <summary>Stable provider identifier used by the upload endpoint.</summary>
    string Provider { get; }

    /// <summary>Parses and persists a statement, returning the existing identifier on an identical retry.</summary>
    /// <param name="stream">The provider statement PDF content.</param>
    /// <param name="userId">The identifier of the authenticated owner of the imported records.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>The persisted finance statement identifier, including the previously imported identifier for an identical statement.</returns>
    /// <remarks>Structured finance records are persisted independently of source file retention. Conflicting statements and overlapping periods are rejected.</remarks>
    /// <exception cref="ArgumentException">The user identifier is missing.</exception>
    /// <exception cref="KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions.StatementImportValidationException">The statement cannot be recognised or validated, or conflicts with existing records.</exception>
    Task<int> ImportAsync(Stream stream, string userId, CancellationToken ct = default);
}
