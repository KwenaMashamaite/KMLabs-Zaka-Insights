namespace KMLabs.ZakaInsights.Api.Auth;

/// <summary>
/// Names the authorization policies applied to sessions and budget API access.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Requires the configured integration API key.</summary>
    public const string IntegrationApiKey = "IntegrationApiKey";

    /// <summary>Requires an authenticated user session and rejects personal access tokens.</summary>
    public const string SessionOnly = "SessionOnly";

    /// <summary>Requires a real session for an explicitly provisioned SuperAdmin account.</summary>
    public const string SuperAdminSession = "SuperAdminSession";

    /// <summary>Allows user sessions and personal access tokens that can read budget periods.</summary>
    public const string BudgetRead = "BudgetRead";

    /// <summary>Allows user sessions and personal access tokens that can write budget periods.</summary>
    public const string BudgetWrite = "BudgetWrite";

    /// <summary>Allows user sessions and personal access tokens that can read budget proposals.</summary>
    public const string BudgetProposalRead = "BudgetProposalRead";

    /// <summary>Allows user sessions and personal access tokens that can read budget items.</summary>
    public const string BudgetItemsRead = "BudgetItemsRead";

    /// <summary>Allows user sessions and personal access tokens that can write budget items.</summary>
    public const string BudgetItemsWrite = "BudgetItemsWrite";

    /// <summary>Allows user sessions and personal access tokens that can read budget item transactions.</summary>
    public const string BudgetItemTransactionsRead = "BudgetItemTransactionsRead";
}
