using KMLabs.ZakaInsights.DTOs.Savings;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides savings account, goal, and target operations for the signed-in user.
    /// </summary>
    public interface ISavingsService
    {
        /// <summary>Runs a server-owned final validation and mutation against the same scoped store.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The operation to validate and apply.</param>
        /// <param name="isApplied">Determines whether the outcome should commit.</param>
        /// <param name="ct">Cancels the operation.</param>
        /// <returns>The operation outcome.</returns>
        Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>
        /// Gets accounts that the user has marked as savings accounts.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's savings accounts.</returns>
        Task<IReadOnlyList<SavingsAccountInfo>> GetSavingsAccountsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets imported money-in transactions for the user's savings accounts.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's recorded savings contributions.</returns>
        Task<IReadOnlyList<SavingsContribution>> GetContributionsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets imported transactions that changed the user's savings account balances.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's recorded savings account movements, including credits, debits, and fees.</returns>
        Task<IReadOnlyList<SavingsAccountMovement>> GetAccountMovementsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets savings goals created by the user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's savings goals.</returns>
        Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(CancellationToken ct = default);

        /// <summary>Reads owned savings goals for a proposed change without refreshing or committing goal state.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>Current saved goals, targets, and allocation balances.</returns>
        Task<IReadOnlyList<SavingsGoal>> GetGoalsForApprovalAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets savings goals with allocations recorded on or before the specified date.
        /// </summary>
        /// <param name="asOfDate">The inclusive date at which the goal balances are reported.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's savings goals as they stood at the specified date.</returns>
        Task<IReadOnlyList<SavingsGoal>> GetGoalsAsOfAsync(
            DateTime asOfDate,
            CancellationToken ct = default);

        /// <summary>
        /// Creates a locked savings goal.
        /// </summary>
        /// <param name="request">The goal details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created savings goal.</returns>
        Task<SavingsGoal> CreateGoalAsync(CreateSavingsGoalRequest request, CancellationToken ct = default);

        /// <summary>
        /// Updates an in-progress savings goal while preserving its account and accumulated balances.
        /// </summary>
        /// <param name="goalId">The savings goal identifier.</param>
        /// <param name="request">The updated goal details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated savings goal.</returns>
        Task<SavingsGoal> UpdateGoalAsync(
            int goalId,
            UpdateSavingsGoalRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Gets savings targets created by the user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's savings targets.</returns>
        Task<IReadOnlyList<SavingsTarget>> GetTargetsAsync(CancellationToken ct = default);

        /// <summary>
        /// Creates a savings target.
        /// </summary>
        /// <param name="request">The target details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created savings target.</returns>
        Task<SavingsTarget> CreateTargetAsync(CreateSavingsTargetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Updates a savings target.
        /// </summary>
        /// <param name="id">The target identifier.</param>
        /// <param name="request">The updated target details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated savings target.</returns>
        Task<SavingsTarget> UpdateTargetAsync(int id, UpdateSavingsTargetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Deletes a savings target.
        /// </summary>
        /// <param name="id">The target identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteTargetAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes savings planning data associated with an imported account.
        /// </summary>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteAccountDataAsync(string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Commits available savings movement to goal targets.
        /// </summary>
        /// <param name="goalId">The goal identifier.</param>
        /// <param name="request">The allocation details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated savings goal.</returns>
        Task<SavingsGoal> CommitAllocationAsync(int goalId, CommitSavingsAllocationRequest request, CancellationToken ct = default);

        /// <summary>Records one approved manual allocation without changing preferences or automatically committing the remainder.</summary>
        /// <param name="goalId">The exact owned goal identifier.</param>
        /// <param name="allocation">The approved target and amount.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The goal after committing the approved allocation.</returns>
        Task<SavingsGoal> CommitApprovedAllocationAsync(int goalId, SavingsTargetAllocation allocation, CancellationToken ct = default);

        /// <summary>
        /// Closes a savings goal that has already been met.
        /// </summary>
        /// <param name="goalId">The goal identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The closed savings goal.</returns>
        Task<SavingsGoal> CloseGoalAsync(int goalId, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes savings data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
