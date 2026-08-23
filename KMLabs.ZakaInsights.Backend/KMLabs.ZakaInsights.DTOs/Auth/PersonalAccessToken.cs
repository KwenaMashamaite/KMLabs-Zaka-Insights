namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Describes a personal access token without exposing its secret.
/// </summary>
/// <param name="Id">The token identifier.</param>
/// <param name="Name">The customer-defined token name.</param>
/// <param name="TokenPrefix">The masked token prefix displayed for recognition.</param>
/// <param name="CanReadBudgets">Whether the token can read budget periods.</param>
/// <param name="CanWriteBudgets">Whether the token can create, update, and finalize budget periods.</param>
/// <param name="CanReadBudgetProposal">Whether the token can read budget proposals.</param>
/// <param name="CanReadBudgetItems">Whether the token can read budget items and rule options.</param>
/// <param name="CanWriteBudgetItems">Whether the token can create, update, and delete budget items.</param>
/// <param name="CanReadBudgetItemTransactions">Whether the token can read transactions matched to budget items.</param>
/// <param name="CreatedAt">When the current token secret was created in UTC.</param>
/// <param name="LastUsedAt">When the token was last authenticated in UTC.</param>
/// <param name="ExpiresAt">When the token expires in UTC, or <see langword="null"/> when it does not expire.</param>
/// <param name="RevokedAt">When the token was revoked in UTC.</param>
public sealed record PersonalAccessToken(
    int Id,
    string Name,
    string TokenPrefix,
    bool CanReadBudgets,
    bool CanWriteBudgets,
    bool CanReadBudgetProposal,
    bool CanReadBudgetItems,
    bool CanWriteBudgetItems,
    bool CanReadBudgetItemTransactions,
    DateTime CreatedAt,
    DateTime? LastUsedAt,
    DateTime? ExpiresAt,
    DateTime? RevokedAt);
