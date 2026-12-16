namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Exact customer-supplied values for creating one month of budget planning.</summary>
/// <param name="Month">Any date in the requested month.</param>
/// <param name="Amount">The proposed total amount in rand.</param>
/// <param name="PayDay">The requested budget payday.</param>
public sealed record BudgetChatPeriodRequest(DateTime Month, decimal Amount, int PayDay);
