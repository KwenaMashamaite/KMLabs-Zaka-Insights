using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Explicit edits for an ordinary budget item. Omitted values keep the existing settings.</summary>
/// <param name="ItemId">The owned item identifier.</param>
/// <param name="Name">The replacement name, if requested.</param>
/// <param name="Amount">The replacement amount in rand, if requested.</param>
/// <param name="IsRecurring">The requested recurrence change.</param>
/// <param name="IsMinimumAmount">The requested target type change.</param>
/// <param name="ReplaceMatchingDates">Whether to replace the date bounds, including clearing either one.</param>
/// <param name="FromDate">The proposed first matching date.</param>
/// <param name="ToDate">The proposed last matching date.</param>
/// <param name="ReplaceCategory">Whether to replace or clear the category.</param>
/// <param name="TransactionCategoryId">The replacement category ID or null to clear it when explicitly selected.</param>
/// <param name="Rules">The replacement rules or null to keep existing rules.</param>
/// <param name="ComponentBudgetItemIds">The replacement included component IDs, or null to keep them.</param>
/// <param name="ExcludedComponentBudgetItemIds">The replacement excluded component IDs, or null to keep them.</param>
/// <param name="Icon">The replacement app icon key, if requested.</param>
public sealed record BudgetChatItemEditRequest(
    int ItemId, string? Name = null, decimal? Amount = null, bool? IsRecurring = null, bool? IsMinimumAmount = null,
    bool ReplaceMatchingDates = false, DateTime? FromDate = null, DateTime? ToDate = null, bool ReplaceCategory = false,
    int? TransactionCategoryId = null, IReadOnlyList<CreateBudgetRuleRequest>? Rules = null,
    IReadOnlyList<int>? ComponentBudgetItemIds = null, IReadOnlyList<int>? ExcludedComponentBudgetItemIds = null,
    string? Icon = null);
