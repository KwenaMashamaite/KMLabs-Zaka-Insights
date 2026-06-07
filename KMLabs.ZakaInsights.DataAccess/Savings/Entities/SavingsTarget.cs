namespace KMLabs.ZakaInsights.DataAccess.Savings.Entities
{
    public class SavingsTarget
    {
        public int Id { get; set; }

        public string UserId { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string AccountNumber { get; set; } = null!;

        public decimal TargetAmount { get; set; }

        public DateTime TargetDate { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
