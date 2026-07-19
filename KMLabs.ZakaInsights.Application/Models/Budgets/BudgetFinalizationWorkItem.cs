namespace KMLabs.ZakaInsights.Application.Models.Budgets;

/// <summary>
/// Identifies the user and budget whose post-finalization documents and notifications must be processed.
/// </summary>
/// <param name="UserId">The owner of the finalized budget.</param>
/// <param name="BudgetId">The finalized budget identifier.</param>
public sealed record BudgetFinalizationWorkItem(string UserId, int BudgetId);
