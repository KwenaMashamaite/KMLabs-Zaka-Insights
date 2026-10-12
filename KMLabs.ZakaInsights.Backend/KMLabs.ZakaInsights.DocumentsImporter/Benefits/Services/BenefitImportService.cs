using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.Services;

/// <inheritdoc />
public sealed class BenefitImportService : IBenefitImportService
{
    private readonly IReadOnlyList<IBenefitImporter> _importers;

    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitImportService"/> class.
    /// </summary>
    /// <param name="importers">The registered provider-specific benefit importers.</param>
    internal BenefitImportService(IEnumerable<IBenefitImporter> importers)
    {
        _importers = importers.ToList();
    }

    /// <inheritdoc />
    public Task<int> ImportAsync(
        BenefitType benefitType,
        BenefitProvider provider,
        Enum importType,
        Stream stream,
        string userId,
        CancellationToken ct = default)
    {
        var importer = _importers.SingleOrDefault(item =>
            item.BenefitType == benefitType &&
            item.Provider == provider &&
            item.ImportType.Equals(importType));

        if (importer == null)
        {
            throw new InvalidOperationException(
                $"No benefit importer is registered for benefit '{benefitType}', provider '{provider}' and import type '{importType}'.");
        }

        return importer.ImportAsync(stream, userId, ct);
    }
}
