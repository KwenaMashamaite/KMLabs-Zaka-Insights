using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;
using RuleEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryRule;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class TransactionCategorizationService : ITransactionCategorizationService
    {
        private const string CapitecProvider = "Capitec";
        private const string DiscoveryProvider = "Discovery";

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
                .Where(category => category.UserId == _currentUser.UserId)
                .OrderBy(category => category.Name)
                .ToListAsync(ct);

            return categories.Select(ToDto).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Capitec.CapitecBankTransactionFilter(), ct);
            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(new KMLabs.ZakaInsights.DTOs.Banking.Discovery.DiscoveryBankTransactionFilter(), ct);

            return
            [
                new TransactionCategoryRuleOptions(
                    CapitecProvider,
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
                    DiscoveryProvider,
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

            _categorizationDb.TransactionCategories.Add(category);
            await _categorizationDb.SaveChangesAsync(ct);

            return ToDto(category);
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
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                throw new InvalidOperationException("Transaction category not found.");
            }

            category.Name = request.Name.Trim();
            _categorizationDb.TransactionCategoryRules.RemoveRange(category.Rules);
            category.Rules.Clear();

            foreach (var rule in request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                category.Rules.Add(rule);
            }

            await _categorizationDb.SaveChangesAsync(ct);

            return ToDto(category);
        }

        /// <inheritdoc />
        public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
        {
            var category = await _categorizationDb.TransactionCategories
                .FirstOrDefaultAsync(
                    category => category.Id == id && category.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                return;
            }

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
            await _categorizationDb.TransactionCategories
                .Where(category => category.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private static void Validate(SaveTransactionCategoryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("Category name is required.");
            }

            if (request.Rules.Count == 0)
            {
                throw new InvalidOperationException("Add at least one category rule.");
            }

            foreach (var rule in request.Rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Provider))
                {
                    throw new InvalidOperationException("Each category rule must have a provider.");
                }

                if (string.IsNullOrWhiteSpace(rule.Category) &&
                    string.IsNullOrWhiteSpace(rule.DescriptionContains))
                {
                    throw new InvalidOperationException("Each category rule must have a category, description, or both.");
                }
            }

            EnsureCategoryRulesAreDistinct(request.Rules);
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
                    left.DescriptionContains,
                    left.DescriptionMatchType,
                    right.DescriptionContains,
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
                DescriptionContains = Clean(request.DescriptionContains),
                DescriptionMatchType = ToEntityMatchType(request.DescriptionMatchType)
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
                    .ThenBy(rule => rule.DescriptionContains)
                    .Select(ToRuleDto)
                    .ToList());
        }

        private static TransactionCategoryRule ToRuleDto(RuleEntity rule)
        {
            return new TransactionCategoryRule(
                rule.Id,
                rule.Provider,
                rule.Category,
                rule.DescriptionContains,
                ToDtoMatchType(rule.DescriptionMatchType));
        }

        private static DescriptionMatchType ToDtoMatchType(EntityDescriptionMatchType matchType)
        {
            return matchType switch
            {
                EntityDescriptionMatchType.Equals => DescriptionMatchType.Equals,
                EntityDescriptionMatchType.NotContains => DescriptionMatchType.NotContains,
                _ => DescriptionMatchType.Contains
            };
        }

        private static EntityDescriptionMatchType ToEntityMatchType(DescriptionMatchType matchType)
        {
            return matchType switch
            {
                DescriptionMatchType.Equals => EntityDescriptionMatchType.Equals,
                DescriptionMatchType.NotContains => EntityDescriptionMatchType.NotContains,
                _ => EntityDescriptionMatchType.Contains
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
