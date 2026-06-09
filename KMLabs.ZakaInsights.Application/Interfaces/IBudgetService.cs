using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides budget planning and tracking operations for the signed-in user.
    /// </summary>
    public interface IBudgetService
    {
        /// <summary>
        /// Gets budgets with their current spend.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's budgets.</returns>
        Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default);

        /// <summary>
        /// Creates a budget.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created budget.</returns>
        Task<Budget> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated budget.</returns>
        Task<Budget> UpdateBudgetAsync(int id, UpdateBudgetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Deletes a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteBudgetAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Gets transactions contributing to a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions.</returns>
        Task<IReadOnlyList<BudgetTransaction>> GetBudgetTransactionsAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes budget data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
