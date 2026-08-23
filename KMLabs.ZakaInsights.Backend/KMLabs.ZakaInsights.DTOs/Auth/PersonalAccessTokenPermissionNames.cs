namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Defines the wire-format names of granular personal access token permissions.
/// </summary>
public static class PersonalAccessTokenPermissionNames
{
    /// <summary>Allows budget periods to be read.</summary>
    public const string BudgetsRead = "budgets:read";

    /// <summary>Allows budget periods to be created, updated, or finalized.</summary>
    public const string BudgetsWrite = "budgets:write";

    /// <summary>Allows budget proposals to be read.</summary>
    public const string BudgetProposalRead = "budget-proposal:read";

    /// <summary>Allows budget items and rule options to be read.</summary>
    public const string BudgetItemsRead = "budget-items:read";

    /// <summary>Allows budget items to be created, updated, or deleted.</summary>
    public const string BudgetItemsWrite = "budget-items:write";

    /// <summary>Allows transactions matched to budget items to be read.</summary>
    public const string BudgetItemTransactionsRead = "budget-item-transactions:read";
}
