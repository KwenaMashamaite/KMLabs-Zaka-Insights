namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategory(
        int Id,
        string Name,
        DateTime CreatedAtUtc,
        int? ParentCategoryId,
        string? ParentCategoryName,
        IReadOnlyList<TransactionCategoryRule> Rules,
        IReadOnlyList<TransactionCategoryComponent> Components,
        IReadOnlyList<TransactionCategoryComponent> Parents,
        IReadOnlyList<TransactionCategoryComponent> Subcategories);
}
