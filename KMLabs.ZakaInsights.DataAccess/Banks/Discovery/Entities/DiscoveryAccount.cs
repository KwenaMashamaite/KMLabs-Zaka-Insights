using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoveryAccount
    {
        public int Id { get; set; }

        public string AccountNumber { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string UserId { get; set; } = null!;

        public string? SavingsName { get; set; }

        public decimal? UtilizationTargetPercent { get; set; }

        public DiscoveryAccountType AccountType { get; set; }

        public ICollection<DiscoveryStatementBase> Statements { get; set; }
            = new List<DiscoveryStatementBase>();
    }
}
