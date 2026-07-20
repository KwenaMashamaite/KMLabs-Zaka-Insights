namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    /// <summary>
    /// Provides the details used to create or rename a shared transaction category.
    /// </summary>
    /// <param name="Name">The category name.</param>
    public sealed record SaveCustomTransactionCategoryRequest(string Name);
}
