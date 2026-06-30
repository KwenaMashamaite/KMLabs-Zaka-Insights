namespace KMLabs.ZakaInsights.DataAccess.Categorization.Entities
{
    public sealed class TransactionCategoryComponent
    {
        public int Id { get; set; }

        public int ParentCategoryId { get; set; }

        public TransactionCategory ParentCategory { get; set; } = null!;

        public int ChildCategoryId { get; set; }

        public TransactionCategory ChildCategory { get; set; } = null!;

        public bool IsExcluded { get; set; }

        public string UserId { get; set; } = string.Empty;
    }
}
