using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Application.Models.Auth;

/// <summary>
/// Contains the lifecycle and permission validation outcome for a personal access token.
/// </summary>
/// <param name="IsValid">Whether the token is active and unexpired.</param>
/// <param name="HasRequiredPermissions">Whether the token grants every requested permission.</param>
/// <param name="UserId">The owning account identifier when the token is valid.</param>
/// <param name="CanReadBudgets">Whether budget periods may be read.</param>
/// <param name="CanWriteBudgets">Whether budget periods may be written.</param>
/// <param name="CanReadBudgetProposal">Whether budget proposals may be read.</param>
/// <param name="CanReadBudgetItems">Whether budget items may be read.</param>
/// <param name="CanWriteBudgetItems">Whether budget items may be written.</param>
/// <param name="CanReadBudgetItemTransactions">Whether matched budget-item transactions may be read.</param>
/// <param name="MissingPermissions">The required permission scopes the token does not grant.</param>
public sealed record PersonalAccessTokenValidationResult(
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
