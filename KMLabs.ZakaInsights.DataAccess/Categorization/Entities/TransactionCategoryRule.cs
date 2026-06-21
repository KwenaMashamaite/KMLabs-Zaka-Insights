using KMLabs.ZakaInsights.DataAccess.Rules;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    public sealed class TransactionCategoryRule
    {
        public int Id { get; set; }

        public int TransactionCategoryId { get; set; }

        public TransactionCategory TransactionCategory { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;

        public string Provider { get; set; } = string.Empty;

        public string? Category { get; set; }

        public string? DescriptionValue { get; set; }

        public DescriptionMatchType? DescriptionMatchType { get; set; }

        public string? Name { get; set; }
    }
}
