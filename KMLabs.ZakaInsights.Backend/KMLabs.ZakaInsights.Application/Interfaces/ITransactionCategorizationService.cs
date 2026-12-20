using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Manages user-defined transaction categories and the rules that assign transactions to them.
    /// </summary>
    public interface ITransactionCategorizationService
    {
        /// <summary>
        /// Gets the signed-in user's selected icons for imported bank categories.
        /// </summary>
        /// <param name="ct">Stops the read when requested.</param>
        /// <returns>The user's assigned icons.</returns>
        Task<IReadOnlyList<BankTransactionCategoryIcon>> GetBankCategoryIconsAsync(CancellationToken ct = default);

        /// <summary>
        /// Changes the signed-in user's icon for an imported bank category without modifying bank data.
        /// </summary>
        /// <param name="request">The category name and optional icon. Null clears the preference.</param>
        /// <param name="ct">Stops the operation when requested.</param>
        /// <returns>The resulting selection.</returns>
        /// <exception cref="InvalidOperationException">The icon is invalid or the user does not have the category.</exception>
        Task<BankTransactionCategoryIcon> SaveBankCategoryIconAsync(
            SaveBankTransactionCategoryIconRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Transaction categories owned by the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's transaction categories.</returns>
        Task<IReadOnlyList<TransactionCategory>> GetCategoriesAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets the assignment rules represented by a category, including rules inherited from child categories.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective category rules.</returns>
        Task<IReadOnlyList<TransactionCategoryRule>> GetEffectiveRulesAsync(
            int id,
            CancellationToken ct = default);

        /// <summary>
        /// Gets transactions assigned to a category after applying category rules and exclusions.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="filter">The transaction filter.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions and summaries.</returns>
        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            int id,
            ZInTransactionFilter filter,
            CancellationToken ct = default);

        /// <summary>Gets the category choices without transaction description data.</summary>
        /// <param name="provider">The requested provider, or null for all providers.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The scoped category choices for the current user.</returns>
        Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleCategoryOptionsAsync(string? provider, CancellationToken ct = default);

        /// <summary>
        /// Provider-specific transaction values that can be used in category rules.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The values available for category rules.</returns>
        Task<IReadOnlyList<TransactionCategoryRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default);

        /// <summary>
        /// A transaction category with assignment rules.
        /// </summary>
        /// <param name="request">The category details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The saved category.</returns>
        Task<TransactionCategory> CreateCategoryAsync(SaveTransactionCategoryRequest request, CancellationToken ct = default);

        /// <summary>
        /// A revised transaction category and its assignment rules.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="request">The category details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The saved category.</returns>
        Task<TransactionCategory> UpdateCategoryAsync(
            int id,
            SaveTransactionCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Transaction category removal.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteCategoryAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes transaction categorization data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
