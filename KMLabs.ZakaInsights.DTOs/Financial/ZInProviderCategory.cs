namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>
    /// Represents a user-created transaction category for a financial provider.
    /// </summary>
    /// <param name="Id">The provider category identifier.</param>
    /// <param name="Name">The category name.</param>
    public sealed record ZInProviderCategory(int Id, string Name);
}
