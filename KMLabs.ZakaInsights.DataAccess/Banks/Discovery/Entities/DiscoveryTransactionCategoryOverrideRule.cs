namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoveryTransactionCategoryOverrideRule
    {
        public int Id { get; set; }

        public string UserId { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string Category { get; set; } = null!;

        public string OverrideCategory { get; set; } = null!;

        public DateTime CreatedAtUtc { get; set; }
    }
}
