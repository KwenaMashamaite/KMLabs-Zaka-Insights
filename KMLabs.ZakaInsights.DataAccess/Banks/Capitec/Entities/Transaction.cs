namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class Transaction
    {
        public int Id { get; set; }

        public int StatementId { get; set; }
        public Statement Statement { get; set; } = null!;

        public DateTime Date { get; set; }
        public string Description { get; set; } = null!;
        public string? DescriptionOverride { get; set; }

        public int ClassificationId { get; set; }
        public Classification Classification { get; set; } = null!;
        public string? CategoryOverride { get; set; }

        public decimal? MoneyIn { get; set; }
        public decimal? MoneyOut { get; set; }
        public decimal? Fee { get; set; }

        public decimal Balance { get; set; }
    }
}
