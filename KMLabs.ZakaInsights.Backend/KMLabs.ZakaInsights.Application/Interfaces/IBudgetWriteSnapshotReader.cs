using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>Reads owned budget state for approval previews without initializing periods or sending notifications.</summary>
public interface IBudgetWriteSnapshotReader
{
    /// <summary>Reads already-existing budget summaries without changing data.</summary>
    /// <param name="ct">Cancels the query.</param>
    /// <returns>Existing period summaries for the current account.</returns>
    Task<IReadOnlyList<Budget>> ReadBudgetsForApprovalAsync(CancellationToken ct = default);

    /// <summary>Reads already-existing budget items without changing data.</summary>
    /// <param name="month">Limits the lookup to the specified month when present.</param>
    /// <param name="ct">Cancels the query.</param>
    /// <returns>Existing item summaries for the current account.</returns>
    Task<IReadOnlyList<BudgetItem>> ReadBudgetItemsForApprovalAsync(DateTime? month, CancellationToken ct = default);
}
