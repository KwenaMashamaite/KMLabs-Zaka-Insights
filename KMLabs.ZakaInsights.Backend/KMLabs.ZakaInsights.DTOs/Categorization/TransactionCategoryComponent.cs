namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategoryComponent(
        int CategoryId,
        string Name,
        bool IsExcluded);
}
