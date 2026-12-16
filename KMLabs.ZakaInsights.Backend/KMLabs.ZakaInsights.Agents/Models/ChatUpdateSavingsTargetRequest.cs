namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Edits one savings target.</summary>
/// <param name="TargetId">The exact target identifier.</param>
/// <param name="Name">The replacement target name.</param>
/// <param name="TargetAmount">The target amount.</param>
/// <param name="TargetDate">The target month.</param>
public sealed record ChatUpdateSavingsTargetRequest(int TargetId, string Name, decimal TargetAmount, DateTime TargetDate);
