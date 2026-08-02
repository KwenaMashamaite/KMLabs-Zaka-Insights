namespace KMLabs.ZakaInsights.Application.Models.Auth;

/// <summary>
/// Contains the account identity and granular permissions established from a valid personal access token.
/// </summary>
/// <param name="UserId">The account identifier associated with the token.</param>
/// <param name="CanReadBudgets">Whether budget periods may be read.</param>
/// <param name="CanWriteBudgets">Whether budget periods may be created, updated, or finalized.</param>
/// <param name="CanReadBudgetProposal">Whether budget proposals may be read.</param>
/// <param name="CanReadBudgetItems">Whether budget items and rule options may be read.</param>
/// <param name="CanWriteBudgetItems">Whether budget items may be created, updated, or deleted.</param>
/// <param name="CanReadBudgetItemTransactions">Whether transactions matched to budget items may be read.</param>
public sealed record ValidatedPersonalAccessToken(
    string UserId,
    bool CanReadBudgets,
    bool CanWriteBudgets,
    bool CanReadBudgetProposal,
    bool CanReadBudgetItems,
    bool CanWriteBudgetItems,
    bool CanReadBudgetItemTransactions);
