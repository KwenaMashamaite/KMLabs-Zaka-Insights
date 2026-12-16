namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Specifies a replacement name for one owned custom transaction category.</summary>
/// <param name="CategoryId">The exact shared custom category identifier.</param>
/// <param name="Name">The replacement category name.</param>
public sealed record ChatCustomCategoryEditRequest(int CategoryId, string Name);
