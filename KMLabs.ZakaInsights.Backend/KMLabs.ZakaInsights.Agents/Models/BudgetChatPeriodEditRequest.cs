namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Exact requested changes to an existing budget without moving its period.</summary>
/// <param name="BudgetId">The budget identifier resolved from owned data.</param>
/// <param name="Amount">The replacement total in rand, or null to keep the current total.</param>
/// <param name="PayDay">The replacement payday, or null to keep the current payday.</param>
public sealed record BudgetChatPeriodEditRequest(int BudgetId, decimal? Amount = null, int? PayDay = null);
