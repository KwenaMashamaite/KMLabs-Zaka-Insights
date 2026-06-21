using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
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
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<TransactionCategorizationService> _logger;

        public TransactionCategorizationService(
            CategorizationDbContext categorizationDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ICurrentUserContext currentUser,
            ILogger<TransactionCategorizationService> logger)
        {
            _categorizationDb = categorizationDb;
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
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

            var categoryIds = new HashSet<int> { id };
            var pendingCategoryIds = new Queue<int>();
            pendingCategoryIds.Enqueue(id);

            while (pendingCategoryIds.TryDequeue(out var parentCategoryId))
            {
                foreach (var childCategoryId in components
                    .Where(component => component.ParentCategoryId == parentCategoryId)
                    .Select(component => component.ChildCategoryId))
                {
                    if (categoryIds.Add(childCategoryId))
                    {
                        pendingCategoryIds.Enqueue(childCategoryId);
                    }
                }
            }

            var rules = await _categorizationDb.TransactionCategoryRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .Where(rule => categoryIds.Contains(rule.TransactionCategoryId))
                .OrderBy(rule => rule.Provider)
                .ThenBy(rule => rule.Category)
                .ThenBy(rule => rule.DescriptionValue)
                .ToListAsync(ct);

            return rules.Select(ToRuleDto).ToList();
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
            var components = await GetValidatedComponentsAsync(request.ComponentCategoryIds, null, ct);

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

            foreach (var component in components.Select(ToComponentEntity))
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

            var components = await GetValidatedComponentsAsync(request.ComponentCategoryIds, id, ct);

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

            foreach (var component in components.Select(ToComponentEntity))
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

        private async Task<IReadOnlyList<CategoryEntity>> GetValidatedComponentsAsync(
            IReadOnlyList<int>? componentCategoryIds,
            int? parentCategoryId,
            CancellationToken ct)
        {
            if (componentCategoryIds == null || componentCategoryIds.Count == 0)
            {
                return [];
            }

            var distinctIds = componentCategoryIds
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

            return components;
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
            var hasComponents = request.ComponentCategoryIds?.Count > 0;

            if (hasRules && hasComponents)
            {
                throw new InvalidOperationException("A category can use rules or other categories, not both.");
            }

            if (!hasRules && !hasComponents)
            {
                throw new InvalidOperationException("Add at least one category rule or select one or more categories.");
            }

            foreach (var rule in request.Rules)
            {
                if (!IsValidMatchType(rule.DescriptionMatchType))
                {
                    throw new InvalidOperationException("Each category rule must have a description match type.");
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

        private static bool IsValidMatchType(DescriptionMatchType matchType)
        {
            return Enum.IsDefined(matchType) && matchType != 0;
        }

        private static void EnsureCategoryRulesAreDistinct(
            IReadOnlyList<SaveTransactionCategoryRuleRequest> rules)
        {
            for (var outerIndex = 0; outerIndex < rules.Count; outerIndex++)
            {
                for (var innerIndex = outerIndex + 1; innerIndex < rules.Count; innerIndex++)
                {
                    if (!RulesOverlap(rules[outerIndex], rules[innerIndex]))
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        "Category rules must be distinct. Remove duplicate or overlapping category rules.");
                }
            }
        }

        private static bool RulesOverlap(
            SaveTransactionCategoryRuleRequest left,
            SaveTransactionCategoryRuleRequest right)
        {
            return RuleValueOverlaps(left.Provider, right.Provider) &&
                RuleValueOverlaps(left.Category, right.Category) &&
                DescriptionRuleOverlaps(
                    left.DescriptionValue,
                    left.DescriptionMatchType,
                    right.DescriptionValue,
                    right.DescriptionMatchType);
        }

        private static bool RuleValueOverlaps(string? left, string? right)
        {
            return string.IsNullOrWhiteSpace(left) ||
                string.IsNullOrWhiteSpace(right) ||
                string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool DescriptionRuleOverlaps(
            string? left,
            DescriptionMatchType leftMatchType,
            string? right,
            DescriptionMatchType rightMatchType)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return true;
            }

            var leftValue = left.Trim();
            var rightValue = right.Trim();

            if (leftMatchType == DescriptionMatchType.NotContains ||
                rightMatchType == DescriptionMatchType.NotContains)
            {
                if (leftMatchType == DescriptionMatchType.NotContains &&
                    rightMatchType == DescriptionMatchType.NotContains)
                {
                    return true;
                }

                var excluded = leftMatchType == DescriptionMatchType.NotContains ? leftValue : rightValue;
                var included = leftMatchType == DescriptionMatchType.NotContains ? rightValue : leftValue;

                return !included.Contains(excluded, StringComparison.OrdinalIgnoreCase);
            }

            if (leftMatchType == DescriptionMatchType.Equals &&
                rightMatchType == DescriptionMatchType.Equals)
            {
                return string.Equals(leftValue, rightValue, StringComparison.OrdinalIgnoreCase);
            }

            return leftValue.Contains(rightValue, StringComparison.OrdinalIgnoreCase) ||
                rightValue.Contains(leftValue, StringComparison.OrdinalIgnoreCase);
        }

        private static RuleEntity ToRuleEntity(SaveTransactionCategoryRuleRequest request)
        {
            return new RuleEntity
            {
                Provider = request.Provider.Trim(),
                Category = Clean(request.Category),
                DescriptionValue = Clean(request.DescriptionValue),
                DescriptionMatchType = ToEntityMatchType(request.DescriptionMatchType)
            };
        }

        private static ComponentEntity ToComponentEntity(CategoryEntity category)
        {
            return new ComponentEntity
            {
                ChildCategoryId = category.Id
            };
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
                        component.ChildCategory.Name))
                    .ToList(),
                category.ParentComponents
                    .OrderBy(component => component.ParentCategory.Name)
                    .Select(component => new TransactionCategoryComponent(
                        component.ParentCategoryId,
                        component.ParentCategory.Name))
                    .ToList());
        }

        private static TransactionCategoryRule ToRuleDto(RuleEntity rule)
        {
            return new TransactionCategoryRule(
                rule.Id,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                ToDtoMatchType(rule.DescriptionMatchType));
        }

        private static DescriptionMatchType ToDtoMatchType(EntityDescriptionMatchType matchType)
        {
            return matchType switch
            {
                EntityDescriptionMatchType.Equals => DescriptionMatchType.Equals,
                EntityDescriptionMatchType.Contains => DescriptionMatchType.Contains,
                EntityDescriptionMatchType.NotContains => DescriptionMatchType.NotContains,
                _ => throw new InvalidOperationException("Unsupported description match type.")
            };
        }

        private static EntityDescriptionMatchType ToEntityMatchType(DescriptionMatchType matchType)
        {
            return matchType switch
            {
                DescriptionMatchType.Equals => EntityDescriptionMatchType.Equals,
                DescriptionMatchType.Contains => EntityDescriptionMatchType.Contains,
                DescriptionMatchType.NotContains => EntityDescriptionMatchType.NotContains,
                _ => throw new InvalidOperationException("Description match type is required.")
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
