using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<TransactionCategorizationService> _logger;

        public TransactionCategorizationService(
            CategorizationDbContext categorizationDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            IFinancialDataService financialDataService,
            ICurrentUserContext currentUser,
            ILogger<TransactionCategorizationService> logger)
        {
            _categorizationDb = categorizationDb;
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _financialDataService = financialDataService;
            _currentUser = currentUser;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategory>> GetCategoriesAsync(CancellationToken ct = default)
        {
            var categories = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(category => category.Rules)
                .Include(category => category.Components)
                    .ThenInclude(component => component.ChildCategory)
                .Include(category => category.ParentComponents)
                    .ThenInclude(component => component.ParentCategory)
                .Where(category => category.UserId == _currentUser.UserId)
                .OrderBy(category => category.Name)
                .ToListAsync(ct);

            return categories.Select(ToDto).ToList();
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

            var membership = ResolveCategoryMembership(id, components);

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
                .Select(rule => ToRuleDto(rule, membership.ExcludedCategoryIds.Contains(rule.TransactionCategoryId)))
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
        public async Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Capitec.CapitecBankTransactionFilter(), ct);
            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Discovery.DiscoveryBankTransactionFilter(), ct);

            return
            [
                new TransactionCategoryRuleOptions(
                    FinancialProviders.CapitecName,
                    capitecTransactions
                        .Select(transaction => transaction.Classification)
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
                    discoveryTransactions
                        .Select(transaction => transaction.Type)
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
                request.Rules.Count > 0,
                null,
                ct);

            var category = new CategoryEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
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
                .Include(category => category.Components)
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                throw new InvalidOperationException("Transaction category not found.");
            }

            var componentSelections = await GetValidatedComponentsAsync(
                request.ComponentCategoryIds,
                request.ExcludedComponentCategoryIds,
                request.Rules.Count > 0,
                id,
                ct);

            category.Name = request.Name.Trim();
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

            return await GetCategoryAsync(category.Id, ct);
        }

        private async Task<TransactionCategory> GetCategoryAsync(int id, CancellationToken ct)
        {
            var category = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(item => item.Rules)
                .Include(item => item.Components)
                    .ThenInclude(component => component.ChildCategory)
                .Include(item => item.ParentComponents)
                    .ThenInclude(component => component.ParentCategory)
                .SingleAsync(
                    item => item.Id == id && item.UserId == _currentUser.UserId,
                    ct);

            return ToDto(category);
        }

        /// <inheritdoc />
        public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
        {
            var category = await _categorizationDb.TransactionCategories
                .Include(category => category.Components)
                .Include(category => category.ParentComponents)
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                return;
            }

            _categorizationDb.TransactionCategoryComponents.RemoveRange(category.Components);
            _categorizationDb.TransactionCategoryComponents.RemoveRange(category.ParentComponents);
            _categorizationDb.TransactionCategories.Remove(category);
            await _categorizationDb.SaveChangesAsync(ct);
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
        }

        private async Task<IReadOnlyList<ComponentSelection>> GetValidatedComponentsAsync(
            IReadOnlyList<int>? componentCategoryIds,
            IReadOnlyList<int>? excludedComponentCategoryIds,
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
            if (category.Components.Count > 0)
            {
                var included = MatchesCategoryRules(category.Rules, transaction) ||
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
                transaction.Description.Contains(rule.DescriptionValue.Trim(), StringComparison.OrdinalIgnoreCase);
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
                DescriptionMatchType.NotContains => !description.Contains(value, StringComparison.OrdinalIgnoreCase),
                _ => description.Contains(value, StringComparison.OrdinalIgnoreCase)
            };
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

        private static TransactionCategory ToDto(CategoryEntity category)
        {
            return new TransactionCategory(
                category.Id,
                category.Name,
                category.CreatedAtUtc,
                category.Rules
                    .OrderBy(rule => rule.Provider)
                    .ThenBy(rule => rule.Category)
                    .ThenBy(rule => rule.DescriptionValue)
                    .Select(ToRuleDto)
                    .ToList(),
                category.Components
                    .OrderBy(component => component.ChildCategory.Name)
                    .Select(component => new TransactionCategoryComponent(
                        component.ChildCategoryId,
                        component.ChildCategory.Name,
                        component.IsExcluded))
                    .ToList(),
                category.ParentComponents
                    .OrderBy(component => component.ParentCategory.Name)
                    .Select(component => new TransactionCategoryComponent(
                        component.ParentCategoryId,
                        component.ParentCategory.Name,
                        component.IsExcluded))
                    .ToList());
        }

        private static TransactionCategoryRule ToRuleDto(RuleEntity rule)
        {
            return ToRuleDto(rule, false);
        }

        private static TransactionCategoryRule ToRuleDto(RuleEntity rule, bool isExcluded)
        {
            return new TransactionCategoryRule(
                rule.Id,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                ToDtoMatchType(rule.DescriptionMatchType),
                rule.Name,
                isExcluded);
        }

        private static DescriptionMatchType? ToDtoMatchType(EntityDescriptionMatchType? matchType)
        {
            return matchType switch
            {
                EntityDescriptionMatchType.Equals => DescriptionMatchType.Equals,
                EntityDescriptionMatchType.Contains => DescriptionMatchType.Contains,
                EntityDescriptionMatchType.NotContains => DescriptionMatchType.NotContains,
                null => null,
                _ => throw new InvalidOperationException("Unsupported description match type.")
            };
        }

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
    }
}
