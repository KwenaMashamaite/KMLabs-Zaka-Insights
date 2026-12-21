using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides budget planning and spend tracking for the signed-in user.
    /// </summary>
    public interface IBudgetService
    {
        /// <summary>Runs a server-owned final validation and mutation against the same scoped store.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The operation to validate and apply.</param>
        /// <param name="isApplied">Determines whether the outcome should commit.</param>
        /// <param name="ct">Cancels the operation.</param>
        /// <returns>The operation outcome.</returns>
        Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>
        /// Budget items with their current spend progress.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's budget items.</returns>
        Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets budget items matching an optional month and customer-facing name.
        /// </summary>
        /// <param name="budgetMonth">A date within the owning budget month.</param>
        /// <param name="name">The exact customer-facing budget item name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching budget items with their spend progress.</returns>
        Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(
            DateTime? budgetMonth,
            string? name,
            CancellationToken ct = default);

        /// <summary>Gets budget picker options without calculating allocations or matching transactions.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>Selectable months for the signed-in user, newest first.</returns>
        Task<IReadOnlyList<BudgetPeriodOption>> GetBudgetPeriodOptionsAsync(CancellationToken ct = default);

        /// <summary>Gets planning totals for exactly one budget month.</summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="budgetMonth">The month within that budget.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The requested month, or null if it does not belong to the signed-in user.</returns>
        Task<Budget?> GetBudgetPeriodAsync(int id, DateTime budgetMonth, CancellationToken ct = default);

        /// <summary>Gets the selected period's items with their spend progress.</summary>
        /// <param name="budgetId">The owning budget identifier.</param>
        /// <param name="budgetMonth">The month within that budget.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The requested period's items.</returns>
        Task<IReadOnlyList<BudgetItem>> GetBudgetItemsForPeriodAsync(
            int budgetId, DateTime budgetMonth, CancellationToken ct = default);

        /// <summary>Gets one item within an exact budget period.</summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="budgetId">The owning budget identifier.</param>
        /// <param name="budgetMonth">The month within that budget.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The requested item if the identifier, period and user all match.</returns>
        Task<BudgetItem?> GetBudgetItemAsync(int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default);

        /// <summary>Gets spending history for the selected recurring item's series.</summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="budgetId">The owning budget identifier.</param>
        /// <param name="budgetMonth">The month within that budget.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>Matching history, or null if the requested item does not exist in the period.</returns>
        Task<IReadOnlyList<BudgetItem>?> GetRecurringBudgetItemHistoryAsync(
            int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default);

        /// <summary>Gets the current period and its spending status without reading unrelated periods.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The active budget status, including the case where there is no active budget.</returns>
        Task<CurrentBudgetStatus> GetCurrentBudgetStatusAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets lightweight identifiers and dates for the user's available budget periods.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The available budget periods without allocation calculations.</returns>
        Task<IReadOnlyList<BudgetPeriodInfo>> GetBudgetPeriodsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets spend summaries for customer-managed reportable budget items in a bounded month range.
        /// </summary>
        /// <param name="fromBudgetMonth">The first budget month to include.</param>
        /// <param name="toBudgetMonth">The final budget month to include.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching budget-item spend summaries.</returns>
        Task<IReadOnlyList<BudgetItemSpendSummary>> GetBudgetItemSpendSummariesAsync(
            DateTime fromBudgetMonth,
            DateTime toBudgetMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Budgets available for planning.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's budgets.</returns>
        Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default);

        /// <summary>
        /// Prepares values for a new budget period, including a suggested amount if salary income is available.
        /// </summary>
        /// <param name="budgetMonth">The month represented by the budget period.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The proposed budget-period values.</returns>
        Task<BudgetPeriodProposal> GetBudgetPeriodProposalAsync(
            DateTime budgetMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Creates a budget.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created budgets.</returns>
        Task<IReadOnlyList<Budget>> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The revised budgets.</returns>
        Task<IReadOnlyList<Budget>> UpdateBudgetAsync(int id, UpdateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Finalizes a closed budget period, makes its budget items read-only, and queues document generation and
        /// email delivery without waiting for that background work to complete.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The finalized budget period after the finalized state has been persisted.</returns>
        Task<Budget> FinalizeBudgetAsync(int id, CancellationToken ct = default);

        /// <summary>Deletes the current user’s budget period and its items unless it has been finalized.</summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">Cancels the deletion.</param>
        Task DeleteBudgetAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Provider-specific transaction values used for budget matching.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transaction values available for budget matching.</returns>
        Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default);

        /// <summary>
        /// Creates a budget item defined by spend-matching rules.
        /// </summary>
        /// <param name="request">The budget item details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget item with its calculated spend progress.</returns>
        Task<BudgetItem> CreateBudgetItemAsync(CreateBudgetItemRequest request, CancellationToken ct = default);

        /// <summary>
        /// Updates a budget item and its spend-matching rules.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="request">The budget item details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget item with its calculated spend progress.</returns>
        Task<BudgetItem> UpdateBudgetItemAsync(int id, UpdateBudgetItemRequest request, CancellationToken ct = default);

        /// <summary>
        /// Removes a budget item.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteBudgetItemAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Gets transactions that contribute to a budget item's spend progress.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions.</returns>
        Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(int id, CancellationToken ct = default);

        /// <summary>Gets budget transactions with optional source records for transaction actions.</summary>
        Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(
            int id, bool includeLedgerTransaction, CancellationToken ct = default);

        /// <summary>
        /// Verifies that budget items which depend on a transaction category still allocate distinct transactions.
        /// </summary>
        /// <param name="categoryId">The transaction category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task EnsureCategoryBudgetItemsRemainValidAsync(int categoryId, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes budget data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
