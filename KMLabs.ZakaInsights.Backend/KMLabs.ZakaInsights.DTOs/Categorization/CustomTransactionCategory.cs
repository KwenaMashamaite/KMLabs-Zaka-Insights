namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    /// <summary>
    /// Represents a user-defined transaction category available across financial providers.
    /// </summary>
    /// <param name="Id">The category identifier.</param>
    /// <param name="Name">The category name.</param>
    /// <param name="CreatedAtUtc">When the category was created.</param>
    /// <param name="UpdatedAtUtc">When the category was last modified.</param>
    /// <param name="Icon">The optional artwork identifier.</param>
    public sealed record CustomTransactionCategory(
        int Id,
        string Name,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc,
        string? Icon = null);
}
