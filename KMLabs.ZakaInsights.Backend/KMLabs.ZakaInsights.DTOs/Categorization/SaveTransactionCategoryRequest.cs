namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record SaveTransactionCategoryRequest(
        string Name,
        IReadOnlyList<SaveTransactionCategoryRuleRequest> Rules,
        IReadOnlyList<int> ComponentCategoryIds,
        IReadOnlyList<int>? ExcludedComponentCategoryIds = null,
        int? ParentCategoryId = null,
        string? Icon = null);
}
