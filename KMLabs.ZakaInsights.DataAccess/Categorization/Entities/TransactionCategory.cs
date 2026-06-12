namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    public sealed class TransactionCategory
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; }

        public ICollection<TransactionCategoryRule> Rules { get; set; } = new List<TransactionCategoryRule>();
    }
}
