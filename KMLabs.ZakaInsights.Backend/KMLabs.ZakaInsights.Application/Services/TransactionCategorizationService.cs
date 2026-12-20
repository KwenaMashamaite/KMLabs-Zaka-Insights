using System.Transactions;
using System.Text.RegularExpressions;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using BankCategoryIconEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.BankTransactionCategoryIcon;
using ComponentEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryComponent;
using CategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;
using RuleEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryRule;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class TransactionCategorizationService : ITransactionCategorizationService
    {
        private readonly CategorizationDbContext _categorizationDb;
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly IFinancialDataService _financialDataService;
        private readonly ICustomTransactionCategoryService _customTransactionCategoryService;
        private readonly ICurrentUserContext _currentUser;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TransactionCategorizationService> _logger;
        private readonly IMapper _mapper;

        /// <summary>
        /// Creates a new transaction categorization service.
        /// </summary>
        /// <param name="categorizationDb">The categorization data context.</param>
        /// <param name="capitecBankService">The Capitec Bank service.</param>
        /// <param name="discoveryBankService">The Discovery Bank service.</param>
        /// <param name="financialDataService">The unified financial data service.</param>
        /// <param name="customTransactionCategoryService">The shared custom transaction category service.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="serviceProvider">The scoped service provider.</param>
        /// <param name="logger">The logger used for categorization diagnostics.</param>
        /// <param name="mapper">The object mapper.</param>
        public TransactionCategorizationService(
            CategorizationDbContext categorizationDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            IFinancialDataService financialDataService,
            ICustomTransactionCategoryService customTransactionCategoryService,
            ICurrentUserContext currentUser,
            IServiceProvider serviceProvider,
            ILogger<TransactionCategorizationService> logger,
            IMapper mapper)
        {
            _categorizationDb = categorizationDb;
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _financialDataService = financialDataService;
            _customTransactionCategoryService = customTransactionCategoryService;
            _currentUser = currentUser;
            _serviceProvider = serviceProvider;
            _logger = logger;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BankTransactionCategoryIcon>> GetBankCategoryIconsAsync(CancellationToken ct = default)
        {
            var icons = await _categorizationDb.BankTransactionCategoryIcons
                .AsNoTracking()
                .Where(selection => selection.UserId == _currentUser.UserId)
                .OrderBy(selection => selection.Category)
                .ToListAsync(ct);

            return _mapper.Map<List<BankTransactionCategoryIcon>>(icons);
        }

        /// <inheritdoc />
        public async Task<BankTransactionCategoryIcon> SaveBankCategoryIconAsync(
            SaveBankTransactionCategoryIconRequest request,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var icon = Utilities.TransactionCategoryIcon.Validate(request.Icon);
            if (string.IsNullOrWhiteSpace(request.Category))
            {
                throw new InvalidOperationException("Bank category is required.");
            }

            var categoryKey = request.Category.Trim().ToUpperInvariant();
            var userId = _currentUser.UserId;
            var selection = await _categorizationDb.BankTransactionCategoryIcons
                .SingleOrDefaultAsync(item => item.UserId == userId && item.CategoryKey == categoryKey, ct);

            if (icon is null && selection is not null)
            {
                _categorizationDb.BankTransactionCategoryIcons.Remove(selection);
                await _categorizationDb.SaveChangesAsync(ct);
                return _mapper.Map<BankTransactionCategoryIcon>(request with { Category = selection.Category });
            }

            var capitecCategories = await _capitecBankService.GetTransactionCategoriesAsync(ct);
            var discoveryCategories = await _discoveryBankService.GetTransactionCategoriesAsync(ct);
            var category = capitecCategories
                .Concat(discoveryCategories)
                .Select(name => name.Trim())
                .FirstOrDefault(name => name.ToUpperInvariant() == categoryKey);

            if (category is null)
            {
                throw new InvalidOperationException("Bank category not found.");
            }

            if (icon is null)
            {
                return _mapper.Map<BankTransactionCategoryIcon>(request with { Category = category });
            }

            if (selection is null)
            {
                selection = new BankCategoryIconEntity
                {
                    UserId = userId,
                    CategoryKey = categoryKey,
                    Category = category,
                    Icon = icon
                };
                _categorizationDb.BankTransactionCategoryIcons.Add(selection);
            }
            else
            {
                selection.Icon = icon;
            }

            await _categorizationDb.SaveChangesAsync(ct);
            return _mapper.Map<BankTransactionCategoryIcon>(selection);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategory>> GetCategoriesAsync(CancellationToken ct = default)
        {
            var categories = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(category => category.Rules)
                .Include(category => category.ParentCategory)
                .Include(category => category.Subcategories)
                .Include(category => category.Components)
                    .ThenInclude(component => component.ChildCategory)
                .Include(category => category.ParentComponents)
                    .ThenInclude(component => component.ParentCategory)
                .Where(category => category.UserId == _currentUser.UserId)
                .OrderBy(category => category.Name)
                .ToListAsync(ct);

            return categories.Select(_mapper.Map<TransactionCategory>).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategoryRule>> GetEffectiveRulesAsync(
            int id,
            CancellationToken ct = default)
        {
            var categoryExists = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .AnyAsync(category => category.Id == id && category.UserId == _currentUser.UserId, ct);

            if (!categoryExists)
            {
                throw new InvalidOperationException("Transaction category not found.");
            }

            var components = await _categorizationDb.TransactionCategoryComponents
                .AsNoTracking()
                .Where(component => component.UserId == _currentUser.UserId)
                .ToListAsync(ct);
            var categoryTree = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Where(category => category.UserId == _currentUser.UserId)
                .Select(category => new CategoryTreeNode(category.Id, category.ParentCategoryId))
                .ToListAsync(ct);

            var membership = ResolveCategoryMembership(id, components);
            membership.IncludedCategoryIds.UnionWith(ResolveSubcategoryIds(id, categoryTree));
            membership.IncludedCategoryIds.ExceptWith(membership.ExcludedCategoryIds);

            var rules = await _categorizationDb.TransactionCategoryRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .Where(rule => membership.IncludedCategoryIds.Contains(rule.TransactionCategoryId) ||
                    membership.ExcludedCategoryIds.Contains(rule.TransactionCategoryId))
                .OrderBy(rule => rule.Provider)
                .ThenBy(rule => rule.Category)
                .ThenBy(rule => rule.DescriptionValue)
                .ToListAsync(ct);

            return rules
                .Select(rule => _mapper.Map<TransactionCategoryRule>(rule) with
                {
                    IsExcluded = membership.ExcludedCategoryIds.Contains(rule.TransactionCategoryId)
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            int id,
            ZInTransactionFilter filter,
            CancellationToken ct = default)
        {
            var categories = await GetCategoriesAsync(ct);
            var category = categories.FirstOrDefault(category => category.Id == id)
                ?? throw new InvalidOperationException("Transaction category not found.");

            var effectiveRules = await GetEffectiveRulesAsync(id, ct);
            var providers = effectiveRules
                .Where(rule => !rule.IsExcluded)
                .Select(rule => rule.Provider)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(provider => FinancialProviders.Resolve(provider)?.Key)
                .Where(provider => !string.IsNullOrWhiteSpace(provider))
                .Select(provider => provider!)
                .ToList();

            if (providers.Count == 0)
            {
                return new ZInTransactionQueryResult([], []);
            }

            var transactions = new List<ZInTransaction>();
            foreach (var provider in providers)
            {
                var result = await _financialDataService.QueryTransactionsAsync(provider, filter, ct);
                transactions.AddRange(result.Transactions
                    .Where(transaction => MatchesCategory(category, transaction, categories)));
            }

            var distinctTransactions = transactions
                .DistinctBy(transaction => new
                {
                    transaction.Provider,
                    transaction.Date,
                    transaction.Description,
                    transaction.Category,
                    transaction.ImportSource,
                    transaction.MoneyIn,
                    transaction.MoneyOut,
                    transaction.Fee,
                    transaction.Balance
                })
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();

            return FinancialTransactionQueryProcessor.Process(distinctTransactions, new ZInTransactionFilter());
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleCategoryOptionsAsync(
            string? provider,
            CancellationToken ct = default)
        {
            var capitec = provider is null || string.Equals(provider, FinancialProviders.CapitecName, StringComparison.OrdinalIgnoreCase);
            var discovery = provider is null || string.Equals(provider, FinancialProviders.DiscoveryName, StringComparison.OrdinalIgnoreCase);
            if (!capitec && !discovery)
            {
                return [];
            }

            var customCategories = (await _customTransactionCategoryService.GetCategoriesAsync(ct))
                .Select(category => category.Name)
                .ToArray();
            var options = new List<TransactionCategoryRuleOptions>();
            if (capitec)
            {
                var categories = await _capitecBankService.GetTransactionCategoriesAsync(ct, includeOverrides: true);
                options.Add(RuleCategoryOptions(FinancialProviders.CapitecName, categories.Concat(customCategories)));
            }

            if (discovery)
            {
                var categories = await _discoveryBankService.GetTransactionCategoriesAsync(ct, includeOverrides: true);
                options.Add(RuleCategoryOptions(FinancialProviders.DiscoveryName, categories.Concat(customCategories)));
            }

            return options;
        }

        private static TransactionCategoryRuleOptions RuleCategoryOptions(string provider, IEnumerable<string> categories)
        {
            return new TransactionCategoryRuleOptions(
                provider,
                categories.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(category => category).ToList(),
                [],
                []);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Capitec.CapitecBankTransactionFilter(), ct);
            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Discovery.DiscoveryBankTransactionFilter(), ct);
            var capitecCategories = await _capitecBankService.GetTransactionCategoriesAsync(ct);
            var discoveryCategories = await _discoveryBankService.GetTransactionCategoriesAsync(ct);
            var customCategories = (await _customTransactionCategoryService.GetCategoriesAsync(ct))
                .Select(category => category.Name)
                .ToList();

            return
            [
                new TransactionCategoryRuleOptions(
                    FinancialProviders.CapitecName,
                    capitecCategories
                        .Concat(customCategories)
                        .Concat(capitecTransactions.Select(transaction => transaction.Classification))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(type => type)
                        .ToList(),
                    capitecTransactions
                        .Select(transaction => transaction.Description)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList(),
                    BuildDescriptionGroups(
                        capitecTransactions.Select(transaction => new TransactionRuleOptionSource(
                            transaction.Classification,
                            transaction.Description)))),
                new TransactionCategoryRuleOptions(
                    FinancialProviders.DiscoveryName,
                    discoveryCategories
                        .Concat(customCategories)
                        .Concat(discoveryTransactions.Select(transaction => transaction.Type))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(type => type)
                        .ToList(),
                    discoveryTransactions
                        .Select(transaction => transaction.Details)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList(),
                    BuildDescriptionGroups(
                        discoveryTransactions.Select(transaction => new TransactionRuleOptionSource(
                            transaction.Type,
                            transaction.Details))))
            ];
        }

        /// <inheritdoc />
        public async Task<TransactionCategory> CreateCategoryAsync(
            SaveTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            Validate(request);
            var componentSelections = await GetValidatedComponentsAsync(
                request.ComponentCategoryIds,
                request.ExcludedComponentCategoryIds,
                request.ParentCategoryId,
                request.Rules.Count > 0,
                null,
                ct);

            var parentCategory = await GetParentCategoryAsync(request.ParentCategoryId, null, ct);
            var category = new CategoryEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                Icon = NormalizeCategoryIcon(request.Icon),
                ParentCategoryId = parentCategory?.Id,
                ParentCategory = parentCategory,
                CreatedAtUtc = DateTime.UtcNow
            };

            foreach (var rule in request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                category.Rules.Add(rule);
            }

            foreach (var component in componentSelections.Select(ToComponentEntity))
            {
                component.UserId = _currentUser.UserId;
                category.Components.Add(component);
            }

            _categorizationDb.TransactionCategories.Add(category);
            await _categorizationDb.SaveChangesAsync(ct);

            return await GetCategoryAsync(category.Id, ct);
        }

        /// <inheritdoc />
        public async Task<TransactionCategory> UpdateCategoryAsync(
            int id,
            SaveTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            Validate(request);

            var category = await _categorizationDb.TransactionCategories
                .Include(category => category.Rules)
                .Include(category => category.ParentCategory)
                .Include(category => category.Components)
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                throw new InvalidOperationException("Transaction category not found.");
            }

            await using var transaction = await _categorizationDb.Database.BeginTransactionAsync(ct);

            var componentSelections = await GetValidatedComponentsAsync(
                request.ComponentCategoryIds,
                request.ExcludedComponentCategoryIds,
                request.ParentCategoryId,
                request.Rules.Count > 0,
                id,
                ct);

            var parentCategory = await GetParentCategoryAsync(request.ParentCategoryId, id, ct);
            category.Name = request.Name.Trim();
            category.Icon = NormalizeCategoryIcon(request.Icon);
            category.ParentCategoryId = parentCategory?.Id;
            category.ParentCategory = parentCategory;
            _categorizationDb.TransactionCategoryRules.RemoveRange(category.Rules);
            _categorizationDb.TransactionCategoryComponents.RemoveRange(category.Components);
            category.Rules.Clear();
            category.Components.Clear();

            foreach (var rule in request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                category.Rules.Add(rule);
            }

            foreach (var component in componentSelections.Select(ToComponentEntity))
            {
                component.UserId = _currentUser.UserId;
                category.Components.Add(component);
            }

            await _categorizationDb.SaveChangesAsync(ct);
            await _serviceProvider
                .GetRequiredService<IBudgetService>()
                .EnsureCategoryBudgetItemsRemainValidAsync(category.Id, ct);
            await transaction.CommitAsync(ct);

            return await GetCategoryAsync(category.Id, ct);
        }

        private async Task<TransactionCategory> GetCategoryAsync(int id, CancellationToken ct)
        {
            var category = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(item => item.Rules)
                .Include(item => item.ParentCategory)
                .Include(item => item.Subcategories)
                .Include(item => item.Components)
                    .ThenInclude(component => component.ChildCategory)
                .Include(item => item.ParentComponents)
                    .ThenInclude(component => component.ParentCategory)
                .SingleAsync(
                    item => item.Id == id && item.UserId == _currentUser.UserId,
                    ct);

            return _mapper.Map<TransactionCategory>(category);
        }

        /// <inheritdoc />
        public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
        {
            var category = await _categorizationDb.TransactionCategories
                .Include(category => category.Components)
                .Include(category => category.ParentComponents)
                .Include(category => category.Subcategories)
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                return;
            }

            _categorizationDb.TransactionCategoryComponents.RemoveRange(category.Components);
            _categorizationDb.TransactionCategoryComponents.RemoveRange(category.ParentComponents);
            await DeleteSubcategoriesAsync(category.Id, ct);
            _categorizationDb.TransactionCategories.Remove(category);
            await _categorizationDb.SaveChangesAsync(ct);
        }

        private async Task DeleteSubcategoriesAsync(int parentCategoryId, CancellationToken ct)
        {
            var subcategories = await _categorizationDb.TransactionCategories
                .Include(category => category.Components)
                .Include(category => category.ParentComponents)
                .Where(category => category.ParentCategoryId == parentCategoryId &&
                    category.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var subcategory in subcategories)
            {
                _categorizationDb.TransactionCategoryComponents.RemoveRange(subcategory.Components);
                _categorizationDb.TransactionCategoryComponents.RemoveRange(subcategory.ParentComponents);
                await DeleteSubcategoriesAsync(subcategory.Id, ct);
                _categorizationDb.TransactionCategories.Remove(subcategory);
            }
        }

        private static string NormalizeCategoryIcon(string? icon)
        {
            return string.IsNullOrWhiteSpace(icon) ? "category" : icon.Trim();
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            _logger.LogInformation("Deleting transaction categorization data for {UserId}.", userId);

            if (Transaction.Current != null)
            {
                await DeleteUserDataCoreAsync(userId, ct);
                return;
            }

            await using var transaction = await _categorizationDb.Database.BeginTransactionAsync(ct);
            try
            {
                await DeleteUserDataCoreAsync(userId, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private async Task DeleteUserDataCoreAsync(string userId, CancellationToken ct)
        {
            await _categorizationDb.TransactionCategoryComponents
                .Where(component => component.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _categorizationDb.TransactionCategories
                .Where(category => category.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _categorizationDb.CustomTransactionCategories
                .Where(category => category.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _categorizationDb.BankTransactionCategoryIcons
                .Where(selection => selection.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<IReadOnlyList<ComponentSelection>> GetValidatedComponentsAsync(
            IReadOnlyList<int>? componentCategoryIds,
            IReadOnlyList<int>? excludedComponentCategoryIds,
            int? owningParentCategoryId,
            bool allowOnlyExcludedComponents,
            int? parentCategoryId,
            CancellationToken ct)
        {
            var includedIds = componentCategoryIds?
                .Distinct()
                .ToList() ?? [];
            var excludedIds = excludedComponentCategoryIds?
                .Distinct()
                .ToList() ?? [];

            if (includedIds.Count == 0 && excludedIds.Count == 0)
            {
                return [];
            }

            if (!allowOnlyExcludedComponents && includedIds.Count == 0 && excludedIds.Count > 0)
            {
                throw new InvalidOperationException("Select at least one category to include before adding exclusions.");
            }

            var duplicateIds = includedIds
                .Intersect(excludedIds)
                .ToList();

            if (duplicateIds.Count > 0)
            {
                throw new InvalidOperationException("A category cannot be both included and excluded.");
            }

            var distinctIds = includedIds
                .Concat(excludedIds)
                .Distinct()
                .ToList();

            if (parentCategoryId.HasValue && distinctIds.Contains(parentCategoryId.Value))
            {
                throw new InvalidOperationException("A category cannot be based on itself.");
            }

            var components = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(category => category.ParentCategory)
                .Include(category => category.Components)
                    .ThenInclude(component => component.ChildCategory)
                .Include(category => category.ParentComponents)
                .Where(category => category.UserId == _currentUser.UserId)
                .Where(category => distinctIds.Contains(category.Id))
                .ToListAsync(ct);

            if (components.Count != distinctIds.Count)
            {
                throw new InvalidOperationException("One or more selected categories could not be found.");
            }

            var allowedComponentParentId = owningParentCategoryId.HasValue
                ? parentCategoryId
                : null;
            if (owningParentCategoryId.HasValue && !allowedComponentParentId.HasValue && components.Count > 0)
            {
                throw new InvalidOperationException("A new subcategory cannot be based on other categories.");
            }

            if (components.Any(category => category.ParentCategoryId != allowedComponentParentId))
            {
                throw new InvalidOperationException(owningParentCategoryId.HasValue
                    ? "A subcategory can only use its own subcategories."
                    : "Subcategories cannot be included or excluded directly.");
            }

            var existingComponents = await _categorizationDb.TransactionCategoryComponents
                .AsNoTracking()
                .Where(component => component.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            if (parentCategoryId.HasValue &&
                distinctIds.Any(childId => CategoryTreeContains(childId, parentCategoryId.Value, existingComponents)))
            {
                throw new InvalidOperationException("Category grouping cannot create a circular category relationship.");
            }

            var categoriesById = components.ToDictionary(category => category.Id);

            return includedIds
                .Select(categoryId => new ComponentSelection(categoriesById[categoryId], false))
                .Concat(excludedIds.Select(categoryId => new ComponentSelection(categoriesById[categoryId], true)))
                .ToList();
        }

        private static bool CategoryTreeContains(
            int categoryId,
            int targetCategoryId,
            IReadOnlyList<ComponentEntity> components)
        {
            if (categoryId == targetCategoryId)
            {
                return true;
            }

            return components
                .Where(component => component.ParentCategoryId == categoryId)
                .Any(component => CategoryTreeContains(component.ChildCategoryId, targetCategoryId, components));
        }

        private async Task<CategoryEntity?> GetParentCategoryAsync(
            int? parentCategoryId,
            int? categoryId,
            CancellationToken ct)
        {
            if (!parentCategoryId.HasValue)
            {
                return null;
            }

            if (categoryId.HasValue && parentCategoryId.Value == categoryId.Value)
            {
                throw new InvalidOperationException("A category cannot be its own parent.");
            }

            var parent = await _categorizationDb.TransactionCategories
                .FirstOrDefaultAsync(category => category.Id == parentCategoryId.Value &&
                    category.UserId == _currentUser.UserId,
                    ct);

            if (parent == null)
            {
                throw new InvalidOperationException("Parent category not found.");
            }

            if (categoryId.HasValue)
            {
                var currentParentId = parent.ParentCategoryId;
                while (currentParentId.HasValue)
                {
                    if (currentParentId.Value == categoryId.Value)
                    {
                        throw new InvalidOperationException("Category nesting cannot create a circular relationship.");
                    }

                    currentParentId = await _categorizationDb.TransactionCategories
                        .AsNoTracking()
                        .Where(category => category.Id == currentParentId.Value &&
                            category.UserId == _currentUser.UserId)
                        .Select(category => category.ParentCategoryId)
                        .FirstOrDefaultAsync(ct);
                }
            }

            return parent;
        }

        private static void Validate(SaveTransactionCategoryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("Category name is required.");
            }

            var hasRules = request.Rules.Count > 0;
            var hasIncludedComponents = request.ComponentCategoryIds?.Count > 0;
            var hasExcludedComponents = request.ExcludedComponentCategoryIds?.Count > 0;
            var hasComponents = hasIncludedComponents || hasExcludedComponents;

            if (!hasRules && !hasIncludedComponents && hasExcludedComponents)
            {
                throw new InvalidOperationException("Select at least one category to include before adding exclusions.");
            }

            if (!hasRules && !hasComponents)
            {
                throw new InvalidOperationException("Add at least one category rule or select one or more categories.");
            }

            foreach (var rule in request.Rules)
            {
                if (!string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                    !IsValidMatchType(rule.DescriptionMatchType))
                {
                    throw new InvalidOperationException("Each category rule with a description must have a description match type.");
                }

                if (string.IsNullOrWhiteSpace(rule.Provider))
                {
                    throw new InvalidOperationException("Each category rule must have a provider.");
                }

                if (string.IsNullOrWhiteSpace(rule.Category) &&
                    string.IsNullOrWhiteSpace(rule.DescriptionValue))
                {
                    throw new InvalidOperationException("Each category rule must have a category, description, or both.");
                }
            }

            EnsureCategoryRulesAreDistinct(request.Rules);
        }

        private static bool IsValidMatchType(DescriptionMatchType? matchType)
        {
            return matchType.HasValue && Enum.IsDefined(matchType.Value) && matchType.Value != 0;
        }

        private static void EnsureCategoryRulesAreDistinct(
            IReadOnlyList<SaveTransactionCategoryRuleRequest> rules)
        {
            for (var outerIndex = 0; outerIndex < rules.Count; outerIndex++)
            {
                for (var innerIndex = outerIndex + 1; innerIndex < rules.Count; innerIndex++)
                {
                    if (!RulesAreEqual(rules[outerIndex], rules[innerIndex]))
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        "Category rules must be distinct. Remove the duplicate category rule.");
                }
            }
        }

        private static bool RulesAreEqual(
            SaveTransactionCategoryRuleRequest left,
            SaveTransactionCategoryRuleRequest right)
        {
            return string.Equals(left.Provider.Trim(), right.Provider.Trim(), StringComparison.OrdinalIgnoreCase) &&
                NormalizedEquals(left.Category, right.Category) &&
                NormalizedEquals(left.DescriptionValue, right.DescriptionValue) &&
                left.DescriptionMatchType == right.DescriptionMatchType;
        }

        private static bool NormalizedEquals(string? left, string? right)
        {
            return string.Equals(Clean(left), Clean(right), StringComparison.OrdinalIgnoreCase);
        }

        private static RuleEntity ToRuleEntity(SaveTransactionCategoryRuleRequest request)
        {
            return new RuleEntity
            {
                Provider = request.Provider.Trim(),
                Category = Clean(request.Category),
                DescriptionValue = Clean(request.DescriptionValue),
                DescriptionMatchType = string.IsNullOrWhiteSpace(request.DescriptionValue)
                    ? null
                    : ToEntityMatchType(request.DescriptionMatchType),
                Name = Clean(request.Name)
            };
        }

        private static ComponentEntity ToComponentEntity(ComponentSelection selection)
        {
            return new ComponentEntity
            {
                ChildCategoryId = selection.Category.Id,
                IsExcluded = selection.IsExcluded
            };
        }

        private static CategoryMembership ResolveCategoryMembership(
            int categoryId,
            IReadOnlyList<ComponentEntity> components)
        {
            return ResolveCategoryMembership(categoryId, components, []);
        }

        private static CategoryMembership ResolveCategoryMembership(
            int categoryId,
            IReadOnlyList<ComponentEntity> components,
            HashSet<int> visitedCategoryIds)
        {
            if (!visitedCategoryIds.Add(categoryId))
            {
                return new CategoryMembership([], []);
            }

            var includedCategoryIds = new HashSet<int> { categoryId };
            var excludedCategoryIds = new HashSet<int>();

            foreach (var component in components.Where(component => component.ParentCategoryId == categoryId))
            {
                var childMembership = ResolveCategoryMembership(
                    component.ChildCategoryId,
                    components,
                    [.. visitedCategoryIds]);

                if (component.IsExcluded)
                {
                    excludedCategoryIds.UnionWith(childMembership.IncludedCategoryIds);
                }
                else
                {
                    includedCategoryIds.UnionWith(childMembership.IncludedCategoryIds);
                    excludedCategoryIds.UnionWith(childMembership.ExcludedCategoryIds);
                }
            }

            includedCategoryIds.ExceptWith(excludedCategoryIds);

            return new CategoryMembership(includedCategoryIds, excludedCategoryIds);
        }

        private static bool MatchesCategory(
            TransactionCategory category,
            ZInTransaction transaction,
            IReadOnlyList<TransactionCategory> categories)
        {
            if (category.Components.Count > 0 || category.Subcategories.Count > 0)
            {
                var included = MatchesCategoryRules(category.Rules, transaction) ||
                    category.Subcategories
                        .Any(subcategory =>
                            categories.FirstOrDefault(child => child.Id == subcategory.CategoryId) is { } childCategory &&
                            MatchesCategory(childCategory, transaction, categories)) ||
                    category.Components
                        .Where(component => !component.IsExcluded)
                        .Any(component =>
                            categories.FirstOrDefault(child => child.Id == component.CategoryId) is { } childCategory &&
                            MatchesCategory(childCategory, transaction, categories));

                if (!included)
                {
                    return false;
                }

                return !category.Components
                    .Where(component => component.IsExcluded)
                    .Any(component =>
                        categories.FirstOrDefault(child => child.Id == component.CategoryId) is { } childCategory &&
                        MatchesCategory(childCategory, transaction, categories));
            }

            return MatchesCategoryRules(category.Rules, transaction);
        }

        private static HashSet<int> ResolveSubcategoryIds(
            int categoryId,
            IReadOnlyList<CategoryTreeNode> categories)
        {
            var result = new HashSet<int>();
            AddSubcategoryIds(categoryId, categories, result);
            return result;
        }

        private static void AddSubcategoryIds(
            int categoryId,
            IReadOnlyList<CategoryTreeNode> categories,
            HashSet<int> result)
        {
            foreach (var child in categories.Where(category => category.ParentCategoryId == categoryId))
            {
                if (!result.Add(child.Id))
                {
                    continue;
                }

                AddSubcategoryIds(child.Id, categories, result);
            }
        }

        private static bool MatchesCategoryRules(
            IReadOnlyList<TransactionCategoryRule> rules,
            ZInTransaction transaction)
        {
            var providerRules = rules
                .Where(rule => ProvidersMatch(rule.Provider, transaction.Provider))
                .ToList();

            if (providerRules.Count == 0)
            {
                return false;
            }

            var exclusions = providerRules
                .Where(rule => rule.DescriptionMatchType == DescriptionMatchType.NotContains)
                .ToList();

            if (exclusions.Any(rule => MatchesCategoryRuleExclusion(rule, transaction)))
            {
                return false;
            }

            var inclusions = providerRules
                .Where(rule => rule.DescriptionMatchType != DescriptionMatchType.NotContains)
                .ToList();

            if (inclusions.Any(rule => MatchesCategoryRule(rule, transaction)))
            {
                return true;
            }

            return exclusions.Any(rule =>
                !string.IsNullOrWhiteSpace(rule.Category) &&
                RuleCategoryMatches(rule, transaction));
        }

        private static bool MatchesCategoryRuleExclusion(
            TransactionCategoryRule rule,
            ZInTransaction transaction)
        {
            return RuleCategoryMatches(rule, transaction) &&
                !string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                DescriptionContainsMatch(transaction.Description, rule.DescriptionValue);
        }

        private static bool RuleCategoryMatches(
            TransactionCategoryRule rule,
            ZInTransaction transaction)
        {
            return string.IsNullOrWhiteSpace(rule.Category) ||
                string.Equals(transaction.Category, rule.Category, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesCategoryRule(
            TransactionCategoryRule rule,
            ZInTransaction transaction)
        {
            if (!ProvidersMatch(rule.Provider, transaction.Provider))
            {
                return false;
            }

            if (!RuleCategoryMatches(rule, transaction))
            {
                return false;
            }

            return DescriptionMatches(rule, transaction.Description);
        }

        private static bool DescriptionMatches(
            TransactionCategoryRule rule,
            string description)
        {
            if (string.IsNullOrWhiteSpace(rule.DescriptionValue))
            {
                return true;
            }

            var value = rule.DescriptionValue.Trim();
            return rule.DescriptionMatchType switch
            {
                DescriptionMatchType.Equals => string.Equals(description, value, StringComparison.OrdinalIgnoreCase),
                DescriptionMatchType.NotContains => !DescriptionContainsMatch(description, value),
                _ => DescriptionContainsMatch(description, value)
            };
        }

        private static bool DescriptionContainsMatch(string description, string value)
        {
            // Preserve the existing term-start boundary while allowing the provider to append a subword.
            var pattern = $@"(?<![A-Za-z0-9]){Regex.Escape(value.Trim())}";
            return Regex.IsMatch(description, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static bool ProvidersMatch(string ruleProvider, string transactionProvider)
        {
            var resolvedRuleProvider = FinancialProviders.Resolve(ruleProvider);
            var resolvedTransactionProvider = FinancialProviders.Resolve(transactionProvider);

            if (resolvedRuleProvider != null && resolvedTransactionProvider != null)
            {
                return string.Equals(resolvedRuleProvider.Key, resolvedTransactionProvider.Key, StringComparison.OrdinalIgnoreCase);
            }

            return string.Equals(ruleProvider, transactionProvider, StringComparison.OrdinalIgnoreCase);
        }

        private static IReadOnlyList<TransactionDescriptionGroup> BuildDescriptionGroups(
            IEnumerable<TransactionRuleOptionSource> values)
        {
            return values
                .Where(value => !string.IsNullOrWhiteSpace(value.Category) &&
                    !string.IsNullOrWhiteSpace(value.Description))
                .GroupBy(value => value.Category, StringComparer.OrdinalIgnoreCase)
                .Select(group => new TransactionDescriptionGroup(
                    group.Key,
                    group
                        .Select(value => value.Description)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList()))
                .OrderBy(group => group.Category)
                .ToList();
        }

        private sealed record TransactionRuleOptionSource(string Category, string Description);

        private static EntityDescriptionMatchType? ToEntityMatchType(DescriptionMatchType? matchType)
        {
            return matchType switch
            {
                DescriptionMatchType.Equals => EntityDescriptionMatchType.Equals,
                DescriptionMatchType.Contains => EntityDescriptionMatchType.Contains,
                DescriptionMatchType.NotContains => EntityDescriptionMatchType.NotContains,
                null => null,
                _ => throw new InvalidOperationException("Description match type is required.")
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private sealed record ComponentSelection(CategoryEntity Category, bool IsExcluded);

        private sealed record CategoryMembership(
            HashSet<int> IncludedCategoryIds,
            HashSet<int> ExcludedCategoryIds);

        private sealed record CategoryTreeNode(int Id, int? ParentCategoryId);
    }
}
