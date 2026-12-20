namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    /// <summary>
    /// Stores a user's optional presentation preference for an imported bank category.
    /// </summary>
    public sealed class BankTransactionCategoryIcon
    {
        /// <summary>The owner of the presentation preference.</summary>
        public required string UserId { get; init; }

        /// <summary>The normalized category name shared across the user's bank providers.</summary>
        public required string CategoryKey { get; init; }

        /// <summary>The imported display name of the category.</summary>
        public required string Category { get; init; }

        /// <summary>The artwork identifier selected by the user.</summary>
        public required string Icon { get; set; }
    }
}
