using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides budget planning and spend tracking for the signed-in user.
    /// </summary>
    public interface IBudgetService
    {
        /// <summary>
        /// Budget plans with their current spend progress.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's budgets.</returns>
        Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default);

        /// <summary>
        /// Salary allocations available for budget planning.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's monthly salary allocations.</returns>
        Task<IReadOnlyList<BudgetSalary>> GetSalariesAsync(CancellationToken ct = default);

        /// <summary>
        /// Prepares the payslip-backed values for a new budget period.
        /// </summary>
        /// <param name="budgetMonth">The month represented by the budget period.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The proposed budget-period values.</returns>
        Task<BudgetPeriodProposal> GetBudgetPeriodProposalAsync(
            DateTime budgetMonth,
            CancellationToken ct = default);

        /// <summary>
        /// A salary allocation used to constrain budget planning.
        /// </summary>
        /// <param name="request">The salary details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created salary allocation.</returns>
        Task<IReadOnlyList<BudgetSalary>> CreateSalaryAsync(CreateBudgetSalaryRequest request, CancellationToken ct = default);

        /// <summary>
        /// A revised salary allocation used for budget planning.
        /// </summary>
        /// <param name="id">The salary allocation identifier.</param>
        /// <param name="request">The salary details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The revised salary allocations.</returns>
        Task<IReadOnlyList<BudgetSalary>> UpdateSalaryAsync(int id, UpdateBudgetSalaryRequest request, CancellationToken ct = default);

        /// <summary>
        /// Provider-specific transaction values used for budget matching.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transaction values available for budget matching.</returns>
        Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default);

        /// <summary>
        /// A budget plan defined by spend-matching rules.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget with its calculated spend progress.</returns>
        Task<Budget> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// A revised budget plan and its spend-matching rules.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget with its calculated spend progress.</returns>
        Task<Budget> UpdateBudgetAsync(int id, UpdateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Budget plan removal.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteBudgetAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Transactions that contribute to a budget's spend progress.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions.</returns>
        Task<IReadOnlyList<BudgetTransaction>> GetBudgetTransactionsAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Verifies that budgets which depend on a transaction category still allocate distinct transactions.
        /// </summary>
        /// <param name="categoryId">The transaction category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task EnsureCategoryBudgetsRemainValidAsync(int categoryId, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes budget data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
