namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    /// <summary>
    /// Provides the details used to create or rename a shared transaction category.
    /// </summary>
    /// <param name="Name">The category name.</param>
    /// <param name="Icon">Optional artwork identifier. Omit it to keep the existing icon on update.</param>
    public sealed record SaveCustomTransactionCategoryRequest(string Name, string? Icon = null);
}
