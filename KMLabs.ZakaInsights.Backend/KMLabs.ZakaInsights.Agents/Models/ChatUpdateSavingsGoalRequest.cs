namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Edits one exact savings goal.</summary>
/// <param name="GoalId">The exact goal identifier.</param>
/// <param name="Name">The replacement goal name.</param>
/// <param name="TargetAmount">The goal amount.</param>
/// <param name="StartDate">The first goal month.</param>
/// <param name="TargetDate">The last goal month.</param>
public sealed record ChatUpdateSavingsGoalRequest(int GoalId, string Name, decimal TargetAmount, DateTime StartDate, DateTime TargetDate);
