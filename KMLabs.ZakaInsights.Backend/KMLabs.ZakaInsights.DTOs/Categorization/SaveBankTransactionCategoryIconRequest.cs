namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    /// <summary>
    /// Assigns or clears a presentation preference without changing an imported bank category.
    /// </summary>
    /// <param name="Category">The imported category name.</param>
    /// <param name="Icon">The artwork identifier to assign, or null to clear the current selection.</param>
    public sealed record SaveBankTransactionCategoryIconRequest(string Category, string? Icon);
}
