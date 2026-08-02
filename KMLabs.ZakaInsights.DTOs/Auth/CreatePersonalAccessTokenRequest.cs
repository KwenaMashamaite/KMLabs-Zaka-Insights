namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Contains the settings used to issue a personal access token.
/// </summary>
/// <param name="Name">The customer-defined token name.</param>
/// <param name="CanReadBudgets">Whether the token can read budget periods.</param>
/// <param name="CanWriteBudgets">Whether the token can create, update, and finalize budget periods.</param>
/// <param name="CanReadBudgetProposal">Whether the token can read budget proposals.</param>
/// <param name="CanReadBudgetItems">Whether the token can read budget items and rule options.</param>
/// <param name="CanWriteBudgetItems">Whether the token can create, update, and delete budget items.</param>
/// <param name="CanReadBudgetItemTransactions">Whether the token can read transactions matched to budget items.</param>
/// <param name="ExpiresAt">When the token expires in UTC, or <see langword="null"/> when it does not expire.</param>
public sealed record CreatePersonalAccessTokenRequest(
    string Name,
    bool CanReadBudgets,
    bool CanWriteBudgets,
    bool CanReadBudgetProposal,
    bool CanReadBudgetItems,
    bool CanWriteBudgetItems,
    bool CanReadBudgetItemTransactions,
    DateTime? ExpiresAt);
