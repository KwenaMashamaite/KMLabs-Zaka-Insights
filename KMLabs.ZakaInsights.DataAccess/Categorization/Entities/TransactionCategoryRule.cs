namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    public sealed class TransactionCategoryRule
    {
        public int Id { get; set; }

        public int TransactionCategoryId { get; set; }

        public TransactionCategory TransactionCategory { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;

        public string Provider { get; set; } = string.Empty;

        public string MatchType { get; set; } = string.Empty;

        public string MatchValue { get; set; } = string.Empty;
    }
}
