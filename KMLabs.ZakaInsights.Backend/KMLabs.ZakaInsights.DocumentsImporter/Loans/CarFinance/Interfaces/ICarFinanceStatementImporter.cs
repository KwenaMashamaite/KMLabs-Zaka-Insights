namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;

/// <summary>Imports a supported provider statement for a specific owner and returns the persisted statement identifier.</summary>
public interface ICarFinanceStatementImporter
{
    /// <summary>Stable provider identifier used by the upload endpoint.</summary>
    string Provider { get; }

    /// <summary>Parses and persists a statement, returning the existing identifier on an identical retry.</summary>
    Task<int> ImportAsync(Stream stream, string userId, CancellationToken ct = default);
}
