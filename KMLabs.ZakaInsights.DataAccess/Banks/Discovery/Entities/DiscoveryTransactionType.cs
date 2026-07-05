namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoveryTransactionType
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? UserId { get; set; }

        public ICollection<DiscoveryTransaction> Transactions { get; set; }
            = new List<DiscoveryTransaction>();
    }
}
