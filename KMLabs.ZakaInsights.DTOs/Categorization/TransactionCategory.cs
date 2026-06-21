namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategory(
        int Id,
        string Name,
        DateTime CreatedAtUtc,
        IReadOnlyList<TransactionCategoryRule> Rules,
        IReadOnlyList<TransactionCategoryComponent> Components,
        IReadOnlyList<TransactionCategoryComponent> Parents);
}
