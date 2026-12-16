namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Adds one target to an owned savings goal.</summary>
/// <param name="GoalId">The exact goal identifier.</param>
/// <param name="Name">The target name.</param>
/// <param name="TargetAmount">The single target amount.</param>
/// <param name="TargetDate">The target month.</param>
public sealed record ChatCreateSavingsTargetRequest(int GoalId, string Name, decimal TargetAmount, DateTime TargetDate);
