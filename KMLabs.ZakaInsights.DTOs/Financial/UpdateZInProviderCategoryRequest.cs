namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>
    /// Provides the revised name for a user-created provider category.
    /// </summary>
    /// <param name="Category">The revised category name.</param>
    public sealed record UpdateZInProviderCategoryRequest(string Category);
}
