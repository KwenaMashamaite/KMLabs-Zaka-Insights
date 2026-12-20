namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    /// <summary>
    /// Represents a user-defined transaction category shared across financial providers.
    /// </summary>
    public sealed class CustomTransactionCategory
    {
        /// <summary>Gets or sets the category identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the owning account identifier.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional artwork identifier.</summary>
        public string? Icon { get; set; }

        /// <summary>Gets or sets when the category was created.</summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>Gets or sets when the category was last modified.</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
