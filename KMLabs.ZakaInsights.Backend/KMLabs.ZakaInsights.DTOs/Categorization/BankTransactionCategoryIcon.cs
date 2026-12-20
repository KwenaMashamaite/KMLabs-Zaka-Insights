namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    /// <summary>
    /// Identifies the artwork selected for an imported bank category.
    /// </summary>
    /// <param name="Category">The imported category name.</param>
    /// <param name="Icon">The selected artwork identifier, or null when no icon is assigned.</param>
    public sealed record BankTransactionCategoryIcon(string Category, string? Icon);
}
