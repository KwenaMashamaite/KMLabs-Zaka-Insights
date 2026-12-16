namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Commits one manual bookkeeping allocation without changing settings.</summary>
/// <param name="GoalId">The exact goal identifier.</param>
/// <param name="TargetId">The exact target identifier within the goal.</param>
/// <param name="Amount">The precise amount to assign to the target.</param>
public sealed record ChatSavingsAllocationRequest(int GoalId, int TargetId, decimal Amount);
