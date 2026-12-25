using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Applies the independent car finance document retention policy after a successful import.</summary>
public sealed class CarFinanceDocumentImportService : ICarFinanceDocumentImportService
{
    private readonly IReadOnlyDictionary<string, ICarFinanceStatementImporter> _importers;
    private readonly CarFinanceDbContext _db;
    private readonly IDocumentService _documents;
    private readonly IUserSettingsService _settings;
    private readonly IFeatureAvailabilityService _features;
    private readonly ICurrentUserContext _currentUser;

    /// <summary>Initializes the car finance document import service.</summary>
    /// <param name="importers">The supported provider-specific statement importers.</param>
    /// <param name="db">The finance context used to link retained documents.</param>
    /// <param name="documents">The protected document storage service.</param>
    /// <param name="settings">The service providing document password status.</param>
    /// <param name="features">The service providing document retention feature availability.</param>
    /// <param name="currentUser">The authenticated user context.</param>
    public CarFinanceDocumentImportService(IEnumerable<ICarFinanceStatementImporter> importers, CarFinanceDbContext db,
        IDocumentService documents, IUserSettingsService settings, IFeatureAvailabilityService features, ICurrentUserContext currentUser)
    {
        _importers = importers.ToDictionary(importer => importer.Provider, StringComparer.OrdinalIgnoreCase);
        _db = db;
        _documents = documents;
        _settings = settings;
        _features = features;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task ImportAsync(Stream content, string provider, string fileName, string? contentType, CancellationToken ct = default)
    {
        if (!_importers.TryGetValue(provider, out var importer))
        {
            throw new StatementImportValidationException("The selected car finance provider is not supported.");
        }

        if (!(await _settings.GetDocumentPasswordStatusAsync(ct)).IsSet)
        {
            throw new DocumentPasswordRequiredException();
        }

        var retain = await _features.IsEnabledAsync(FeatureNames.PersistCarFinanceStatementDocuments, ct);
        await using var copy = new MemoryStream();
        await content.CopyToAsync(copy, ct);
        copy.Position = 0;
        var statementId = await importer.ImportAsync(copy, _currentUser.UserId, ct);
        if (!retain)
        {
            return;
        }

        var statement = await _db.Statements.AsNoTracking()
            .SingleAsync(item => item.Id == statementId && item.Account.UserId == _currentUser.UserId, ct);
        if (statement.DocumentId.HasValue)
        {
            var available = await _documents.GetAvailableIdsAsync([statement.DocumentId.Value], ct);
            if (available.Contains(statement.DocumentId.Value))
            {
                return;
            }
        }

        copy.Position = 0;
        var documentId = await _documents.SaveAsync(copy, fileName, contentType, DocumentType.CarFinanceStatement,
            "CarFinance", importer.Provider, statement.PeriodEnd, ct);
        try
        {
            // Link only if the same previous value remains; another retry may have linked first.
            var linked = await _db.Statements.Where(item => item.Id == statementId &&
                item.Account.UserId == _currentUser.UserId && item.DocumentId == statement.DocumentId)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.DocumentId, (int?)documentId), ct);
            if (linked == 0)
            {
                await _documents.DeleteAsync([documentId], ct);
            }
        }
        catch
        {
            // The structured import is intentionally recoverable on retry. Do not leave an orphan PDF.
            var isLinked = await _db.Statements.AsNoTracking().AnyAsync(item => item.Id == statementId && item.DocumentId == documentId, CancellationToken.None);
            if (!isLinked) await _documents.DeleteAsync([documentId], CancellationToken.None);
            throw;
        }
    }
}
