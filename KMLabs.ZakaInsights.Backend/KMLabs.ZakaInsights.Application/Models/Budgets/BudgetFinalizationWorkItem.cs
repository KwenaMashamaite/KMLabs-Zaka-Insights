namespace KMLabs.ZakaInsights.Application.Models.Budgets;

/// <summary>
/// Identifies one budget-related operation to process outside the originating request.
/// </summary>
/// <param name="UserId">The owner of the budget or document.</param>
/// <param name="BudgetId">The budget identifier, or zero when the operation targets a stored document.</param>
/// <param name="WorkType">The operation to perform.</param>
/// <param name="DocumentId">The selected document identifier when one is required.</param>
/// <param name="ReportThrough">The inclusive reporting date for an interim report.</param>
public sealed record BudgetFinalizationWorkItem(
    string UserId,
    int BudgetId,
    BudgetFinalizationWorkType WorkType,
    string? DocumentId = null,
    DateTime? ReportThrough = null);
