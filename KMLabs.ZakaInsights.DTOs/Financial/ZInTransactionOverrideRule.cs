namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Represents an active rule that applies a category override to future imported transactions.</summary>
    /// <param name="Provider">The financial provider key.</param>
    /// <param name="Id">The provider rule identifier.</param>
    /// <param name="Description">The imported description matched by the rule.</param>
    /// <param name="Category">The imported category matched by the rule.</param>
    /// <param name="OverrideCategory">The category assigned to matching future transactions.</param>
    /// <param name="CreatedAtUtc">When the future override rule was created.</param>
    public sealed record ZInTransactionOverrideRule(
        string Provider,
        int Id,
        string Description,
        string Category,
        string OverrideCategory,
        DateTime CreatedAtUtc);
}
