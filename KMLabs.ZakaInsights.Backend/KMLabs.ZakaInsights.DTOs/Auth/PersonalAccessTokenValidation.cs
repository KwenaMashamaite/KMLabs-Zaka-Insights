namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Describes whether a personal access token is valid and the exact budget permissions it grants.
/// </summary>
/// <param name="IsValid">Whether the supplied token is active and unexpired.</param>
/// <param name="HasRequiredPermissions">Whether the token grants every permission required by the provider.</param>
/// <param name="UserId">The owning account identifier when the token is valid.</param>
/// <param name="CanReadBudgets">Whether budget periods may be read.</param>
/// <param name="CanWriteBudgets">Whether budget periods may be created, updated, or finalized.</param>
/// <param name="CanReadBudgetProposal">Whether budget proposals may be read.</param>
/// <param name="CanReadBudgetItems">Whether budget items and rule options may be read.</param>
/// <param name="CanWriteBudgetItems">Whether budget items may be created, updated, or deleted.</param>
/// <param name="CanReadBudgetItemTransactions">Whether transactions matched to budget items may be read.</param>
/// <param name="MissingPermissions">The required permission scopes the token does not grant.</param>
public sealed record PersonalAccessTokenValidation(
    bool IsValid,
    bool HasRequiredPermissions,
    string? UserId,
    bool CanReadBudgets,
    bool CanWriteBudgets,
    bool CanReadBudgetProposal,
    bool CanReadBudgetItems,
    bool CanWriteBudgetItems,
    bool CanReadBudgetItemTransactions,
    IReadOnlyList<PersonalAccessTokenPermission> MissingPermissions);
