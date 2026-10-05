using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class BenefitsService : IBenefitsService
{
    private readonly IBenefitImportService _benefitImportService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly StandardBankPetrolCardDbContext _standardBankPetrolCardDb;

    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitsService"/> class.
    /// </summary>
    /// <param name="benefitImportService">The provider-neutral benefit import service.</param>
    /// <param name="currentUserContext">The current user context.</param>
    /// <param name="standardBankPetrolCardDb">The Standard Bank petrol-card data context.</param>
    public BenefitsService(
        IBenefitImportService benefitImportService,
        ICurrentUserContext currentUserContext,
        StandardBankPetrolCardDbContext standardBankPetrolCardDb)
    {
        _benefitImportService = benefitImportService;
        _currentUserContext = currentUserContext;
        _standardBankPetrolCardDb = standardBankPetrolCardDb;
    }

    /// <inheritdoc />
    public async Task<BenefitImportResult> ImportAsync(
        Stream content,
        string benefit,
        string provider,
        CancellationToken ct = default)
    {
        var (benefitType, benefitProvider) = ParseSelection(benefit, provider);
        var importType = GetImportType(benefitType, benefitProvider);
        var statementId = await _benefitImportService.ImportAsync(
            benefitType,
            benefitProvider,
            importType,
            content,
            _currentUserContext.UserId,
            ct);

        var statementMonth = await GetStatementMonthAsync(
            benefitType,
            benefitProvider,
            statementId,
            ct);

        return new BenefitImportResult(statementId, statementMonth);
    }

    /// <inheritdoc />
    public async Task LinkDocumentAsync(
        string benefit,
        string provider,
        int statementId,
        int documentId,
        CancellationToken ct = default)
    {
        var (benefitType, benefitProvider) = ParseSelection(benefit, provider);
        if (benefitType != BenefitType.PetrolCard || benefitProvider != BenefitProvider.StandardBank)
        {
            throw new InvalidOperationException("The selected benefit provider is not supported for this benefit.");
        }

        var statement = await _standardBankPetrolCardDb.Statements
            .Include(item => item.PetrolCard)
            .Where(item => item.PetrolCard.UserId == _currentUserContext.UserId)
            .SingleAsync(item => item.Id == statementId, ct);

        statement.DocumentId = documentId;
        await _standardBankPetrolCardDb.SaveChangesAsync(ct);
    }

    private static Enum GetImportType(BenefitType benefitType, BenefitProvider provider)
    {
        if (benefitType == BenefitType.PetrolCard && provider == BenefitProvider.StandardBank)
        {
            return StandardBankPetrolCardImportType.Pdf;
        }

        throw new InvalidOperationException("The selected benefit provider is not supported for this benefit.");
    }

    private async Task<DateTime> GetStatementMonthAsync(
        BenefitType benefitType,
        BenefitProvider provider,
        int statementId,
        CancellationToken ct)
    {
        if (benefitType != BenefitType.PetrolCard || provider != BenefitProvider.StandardBank)
        {
            throw new InvalidOperationException("The selected benefit provider is not supported for this benefit.");
        }

        return await _standardBankPetrolCardDb.Statements
            .Include(statement => statement.PetrolCard)
            .Where(statement => statement.PetrolCard.UserId == _currentUserContext.UserId)
            .Where(statement => statement.Id == statementId)
            .Select(statement => statement.StatementMonth)
            .SingleAsync(ct);
    }

    private static (BenefitType BenefitType, BenefitProvider Provider) ParseSelection(
        string benefit,
        string provider)
    {
        if (!Enum.TryParse<BenefitType>(benefit, true, out var benefitType))
        {
            throw new InvalidOperationException("Benefit type is not supported.");
        }

        if (!Enum.TryParse<BenefitProvider>(provider, true, out var benefitProvider))
        {
            throw new InvalidOperationException("Benefit provider is not supported.");
        }

        return (benefitType, benefitProvider);
    }
}
