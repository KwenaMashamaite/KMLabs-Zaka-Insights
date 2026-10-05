namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains the strongly typed values parsed from a Standard Bank petrol-card statement.
/// </summary>
internal sealed class StandardBankPetrolCardImport
{
    /// <summary>
    /// Gets or initializes the month represented by the statement.
    /// </summary>
    public DateTime StatementMonth { get; init; }

    /// <summary>
    /// Gets or initializes the company name printed on the statement.
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// Gets or initializes the provider-reported transaction total.
    /// </summary>
    public decimal TotalAmount { get; init; }

    /// <summary>
    /// Gets or initializes the vehicle snapshot.
    /// </summary>
    public StandardBankPetrolCardVehicleImport Vehicle { get; init; } = null!;

    /// <summary>
    /// Gets or initializes the fuel-usage snapshot.
    /// </summary>
    public StandardBankPetrolCardUsageImport Usage { get; init; } = null!;

    /// <summary>
    /// Gets or initializes the complete transaction-table rows.
    /// </summary>
    public IReadOnlyList<StandardBankPetrolCardTransactionImport> Transactions { get; init; } = [];
}
