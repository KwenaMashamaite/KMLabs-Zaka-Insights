namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Creates a goal for an unambiguously selected savings account.</summary>
/// <param name="Provider">The provider shown in the savings account list.</param>
/// <param name="AccountSuffix">The last four account digits, not the full identifier.</param>
/// <param name="Name">The goal name.</param>
/// <param name="TargetAmount">The goal amount.</param>
/// <param name="StartDate">The first month of the goal.</param>
/// <param name="TargetDate">The last month of the goal.</param>
public sealed record ChatCreateSavingsGoalRequest(string Provider, string AccountSuffix, string Name, decimal TargetAmount, DateTime StartDate, DateTime TargetDate);
