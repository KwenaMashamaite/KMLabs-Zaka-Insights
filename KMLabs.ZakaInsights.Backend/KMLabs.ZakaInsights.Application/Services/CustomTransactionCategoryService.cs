using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Categorization;
using Microsoft.EntityFrameworkCore;
using CustomCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.CustomTransactionCategory;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class CustomTransactionCategoryService : ICustomTransactionCategoryService
    {
        /// <inheritdoc />
        public async Task<IReadOnlyList<int>> GetAssignmentRuleIdsAsync(int id, CancellationToken ct = default)
        {
            var category = await GetOwnedCategoryAsync(id, tracking: false, ct);
            return await _db.TransactionCategoryRules.AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId && rule.Category == category.Name)
                .OrderBy(rule => rule.Id)
                .Select(rule => rule.Id)
                .ToArrayAsync(ct);
        }

        private readonly CategorizationDbContext _db;
        private readonly ICurrentUserContext _currentUser;
        private readonly IMapper _mapper;

        /// <summary>
        /// Creates a shared custom transaction category service.
        /// </summary>
        /// <param name="db">The categorization data context.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="mapper">The object mapper.</param>
        public CustomTransactionCategoryService(
            CategorizationDbContext db,
            ICurrentUserContext currentUser,
            IMapper mapper)
        {
            _db = db;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CustomTransactionCategory>> GetCategoriesAsync(
            CancellationToken ct = default)
        {
            var categories = await _db.CustomTransactionCategories
                .AsNoTracking()
                .Where(category => category.UserId == _currentUser.UserId)
                .OrderBy(category => category.Name)
                .ToListAsync(ct);

            return _mapper.Map<IReadOnlyList<CustomTransactionCategory>>(categories);
        }

        /// <inheritdoc />
        public async Task<CustomTransactionCategory> GetCategoryAsync(
            int id,
            CancellationToken ct = default)
        {
            var category = await GetOwnedCategoryAsync(id, tracking: false, ct);
            return _mapper.Map<CustomTransactionCategory>(category);
        }

        /// <inheritdoc />
        public async Task<CustomTransactionCategory?> FindCategoryAsync(
            string name,
            CancellationToken ct = default)
        {
            var cleanName = Clean(name);
            if (cleanName == null)
            {
                return null;
            }

            var category = await _db.CustomTransactionCategories
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId &&
                    item.Name.ToLower() == cleanName.ToLower(),
                    ct);
            return category == null ? null : _mapper.Map<CustomTransactionCategory>(category);
        }

        /// <inheritdoc />
        public async Task<CustomTransactionCategory> CreateCategoryAsync(
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var cleanName = Clean(request.Name)
                ?? throw new InvalidOperationException("Category name is required.");
            var icon = ValidateIcon(request.Icon);
            await EnsureUniqueNameAsync(cleanName, null, ct);

            var now = DateTime.UtcNow;
            var category = new CustomCategoryEntity
            {
                UserId = _currentUser.UserId,
                Name = cleanName,
                Icon = icon,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _db.CustomTransactionCategories.Add(category);
            await _db.SaveChangesAsync(ct);

            return _mapper.Map<CustomTransactionCategory>(category);
        }

        /// <inheritdoc />
        public async Task<CustomTransactionCategory> UpdateCategoryAsync(
            int id,
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var cleanName = Clean(request.Name)
                ?? throw new InvalidOperationException("Category name is required.");
            var icon = ValidateIcon(request.Icon);
            var category = await GetOwnedCategoryAsync(id, tracking: true, ct);
            await EnsureUniqueNameAsync(cleanName, id, ct);

            var nameChanged = !string.Equals(category.Name, cleanName, StringComparison.Ordinal);
            var iconChanged = icon != null && !string.Equals(category.Icon, icon, StringComparison.Ordinal);
            if (nameChanged)
            {
                var rules = await _db.TransactionCategoryRules
                    .Where(rule =>
                        rule.UserId == _currentUser.UserId &&
                        rule.Category == category.Name)
                    .ToListAsync(ct);
                foreach (var rule in rules)
                {
                    rule.Category = cleanName;
                }

                category.Name = cleanName;
            }

            if (nameChanged || iconChanged)
            {
                if (iconChanged) category.Icon = icon;
                category.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }

            return _mapper.Map<CustomTransactionCategory>(category);
        }

        /// <inheritdoc />
        public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
        {
            var category = await GetOwnedCategoryAsync(id, tracking: true, ct);
            var rules = await _db.TransactionCategoryRules
                .Where(rule =>
                    rule.UserId == _currentUser.UserId &&
                    rule.Category == category.Name)
                .ToListAsync(ct);
            _db.TransactionCategoryRules.RemoveRange(rules);
            _db.CustomTransactionCategories.Remove(category);
            await _db.SaveChangesAsync(ct);
        }

        private async Task<CustomCategoryEntity> GetOwnedCategoryAsync(
            int id,
            bool tracking,
            CancellationToken ct)
        {
            var query = _db.CustomTransactionCategories
                .Where(category =>
                    category.Id == id &&
                    category.UserId == _currentUser.UserId);
            if (!tracking)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Transaction category not found.");
        }

        private async Task EnsureUniqueNameAsync(
            string name,
            int? excludedId,
            CancellationToken ct)
        {
            var duplicateExists = await _db.CustomTransactionCategories.AnyAsync(
                category =>
                    category.UserId == _currentUser.UserId &&
                    category.Name.ToLower() == name.ToLower() &&
                    (!excludedId.HasValue || category.Id != excludedId.Value),
                ct);
            if (duplicateExists)
            {
                throw new InvalidOperationException("A transaction category with this name already exists.");
            }
        }

        private static string? ValidateIcon(string? icon)
        {
            if (icon == null)
            {
                return null;
            }

            if (icon.Length is < 1 or > 64 ||
                !char.IsAsciiLetterLower(icon[0]) ||
                icon[^1] == '-' ||
                icon.Contains("--", StringComparison.Ordinal) ||
                icon.Any(character => !char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character) && character != '-'))
            {
                throw new InvalidOperationException("The category icon is invalid.");
            }

            return icon;
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
