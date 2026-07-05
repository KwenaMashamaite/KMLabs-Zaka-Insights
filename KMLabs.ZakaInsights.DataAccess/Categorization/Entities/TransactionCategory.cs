namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    public sealed class TransactionCategory
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Icon { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; }

        public int? ParentCategoryId { get; set; }

        public TransactionCategory? ParentCategory { get; set; }

        public ICollection<TransactionCategory> Subcategories { get; set; } = new List<TransactionCategory>();

        public ICollection<TransactionCategoryRule> Rules { get; set; } = new List<TransactionCategoryRule>();

        public ICollection<TransactionCategoryComponent> Components { get; set; } = new List<TransactionCategoryComponent>();

        public ICollection<TransactionCategoryComponent> ParentComponents { get; set; } = new List<TransactionCategoryComponent>();
    }
}
