namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategory(
        int Id,
        string Name,
        DateTime CreatedAtUtc,
        bool IsComponent,
        int? ParentCategoryId,
        string? ParentCategoryName,
        IReadOnlyList<TransactionCategoryRule> Rules,
        IReadOnlyList<TransactionCategoryComponent> Components,
        IReadOnlyList<TransactionCategoryComponent> Parents);
}
