using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DTOs.Benefits;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class BenefitsService : IBenefitsService
{
    /// <inheritdoc />
    public Task<T> InPetrolCardWriteTransactionAsync<T>(string provider, Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
        GetPetrolCardProvider(ParseProvider(provider)).InWriteTransactionAsync(write, isApplied, ct);

    private readonly IBenefitImportService _benefitImportService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IReadOnlyDictionary<BenefitProvider, IPetrolCardProviderAdapter> _petrolCardProviders;

    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitsService"/> class.
    /// </summary>
    /// <param name="benefitImportService">The provider-neutral benefit import service.</param>
    /// <param name="currentUserContext">The current user context.</param>
    /// <param name="petrolCardProviders">The registered provider-owned petrol-card adapters.</param>
    public BenefitsService(
        IBenefitImportService benefitImportService,
        ICurrentUserContext currentUserContext,
        IEnumerable<IPetrolCardProviderAdapter> petrolCardProviders)
    {
        _benefitImportService = benefitImportService;
        _currentUserContext = currentUserContext;
        _petrolCardProviders = petrolCardProviders.ToDictionary(provider => provider.Provider);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PetrolCardBenefit>> GetPetrolCardsAsync(CancellationToken ct = default)
    {
        var cards = new List<PetrolCardBenefit>();
        foreach (var provider in _petrolCardProviders.Values)
        {
            cards.AddRange(await provider.GetPetrolCardsAsync(ct));
        }

        return cards
            .OrderBy(card => card.Provider)
            .ThenBy(card => card.Id)
            .ToList();
    }

    /// <inheritdoc />
    public async Task UpdatePetrolCardLimitAsync(
        string provider,
        int petrolCardId,
        decimal companyLimit,
        CancellationToken ct = default)
    {
        if (companyLimit < 0m)
        {
            throw new InvalidOperationException("Company limit cannot be negative.");
        }

        var adapter = GetPetrolCardProvider(ParseProvider(provider));
        await adapter.UpdateLimitAsync(petrolCardId, companyLimit, ct);
    }

    /// <inheritdoc />
    public async Task<BenefitImportResult> ImportAsync(
        Stream content,
        string benefit,
        string provider,
        CancellationToken ct = default)
    {
        var (benefitType, benefitProvider) = ParseSelection(benefit, provider);
        if (benefitType != BenefitType.PetrolCard)
        {
            throw new InvalidOperationException("The selected benefit type is not supported.");
        }

        var adapter = GetPetrolCardProvider(benefitProvider);
        var statementId = await _benefitImportService.ImportAsync(
            benefitType,
            benefitProvider,
            adapter.ImportType,
            content,
            _currentUserContext.UserId,
            ct);

        var statementMonth = await adapter.GetStatementMonthAsync(statementId, ct);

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
        if (benefitType != BenefitType.PetrolCard)
        {
            throw new InvalidOperationException("The selected benefit provider is not supported for this benefit.");
        }

        await GetPetrolCardProvider(benefitProvider)
            .LinkDocumentAsync(statementId, documentId, ct);
    }

    private IPetrolCardProviderAdapter GetPetrolCardProvider(BenefitProvider provider)
    {
        if (_petrolCardProviders.TryGetValue(provider, out var adapter))
        {
            return adapter;
        }

        throw new InvalidOperationException("The selected benefit provider is not supported for this benefit.");
    }

    private static BenefitProvider ParseProvider(string provider)
    {
        var normalizedProvider = new string(provider
            .Where(char.IsLetterOrDigit)
            .ToArray());
        if (!Enum.TryParse<BenefitProvider>(normalizedProvider, true, out var benefitProvider))
        {
            throw new InvalidOperationException("Benefit provider is not supported.");
        }

        return benefitProvider;
    }

    private static (BenefitType BenefitType, BenefitProvider Provider) ParseSelection(
        string benefit,
        string provider)
    {
        if (!Enum.TryParse<BenefitType>(benefit, true, out var benefitType))
        {
            throw new InvalidOperationException("Benefit type is not supported.");
        }

        var benefitProvider = ParseProvider(provider);

        return (benefitType, benefitProvider);
    }
}
