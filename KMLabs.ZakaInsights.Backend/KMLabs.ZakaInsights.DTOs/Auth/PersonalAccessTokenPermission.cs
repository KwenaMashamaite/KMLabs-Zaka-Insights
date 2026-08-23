using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Identifies a granular permission that may be required from a personal access token.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<PersonalAccessTokenPermission>))]
public enum PersonalAccessTokenPermission
{
    /// <summary>Allows budget periods to be read.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetsRead)]
    BudgetsRead,

    /// <summary>Allows budget periods to be created, updated, or finalized.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetsWrite)]
    BudgetsWrite,

    /// <summary>Allows budget proposals to be read.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetProposalRead)]
    BudgetProposalRead,

    /// <summary>Allows budget items and rule options to be read.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetItemsRead)]
    BudgetItemsRead,

    /// <summary>Allows budget items to be created, updated, or deleted.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetItemsWrite)]
    BudgetItemsWrite,

    /// <summary>Allows transactions matched to budget items to be read.</summary>
    [JsonStringEnumMemberName(PersonalAccessTokenPermissionNames.BudgetItemTransactionsRead)]
    BudgetItemTransactionsRead
}
