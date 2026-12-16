namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Updates one credit utilization target.</summary>
/// <param name="Target">The exact credit account selection.</param>
/// <param name="TargetPercent">The utilization target percentage above zero and at most 100.</param>
public sealed record ChatCreditTargetRequest(ChatAccountTarget Target, decimal TargetPercent);
