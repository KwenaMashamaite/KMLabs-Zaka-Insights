using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>Identifies an exact record using server-verified identifiers, never a model-provided URL.</summary>
/// <param name="Kind">The supported application destination.</param>
/// <param name="RecordId">The identifier returned by the successful write.</param>
/// <param name="ParentId">The owning period or goal ID for child records.</param>
/// <param name="Period">The budget month or transaction date required to verify the exact record.</param>
/// <param name="Provider">The supported bank key for a transaction.</param>
public sealed record FinancialChatRecordDestination(
    FinancialChatRecordKind Kind, int RecordId, int? ParentId = null, DateOnly? Period = null, string? Provider = null)
{
    /// <summary>Gets whether there is enough information to resolve the exact supported record.</summary>
    [JsonIgnore]
    public bool IsValid => RecordId > 0 && (Kind switch
    {
        FinancialChatRecordKind.BudgetPeriod => Period.HasValue && ParentId is null && Provider is null,
        FinancialChatRecordKind.BudgetItem => Period.HasValue && ParentId is > 0 && Provider is null,
        FinancialChatRecordKind.Transaction => Period.HasValue && ParentId is null && (Provider is "Capitec" or "Discovery"),
        FinancialChatRecordKind.SavingsGoal => Period is null && ParentId is null && Provider is null,
        FinancialChatRecordKind.SavingsTarget => Period is null && ParentId is > 0 && Provider is null,
        _ => false
    });
}
