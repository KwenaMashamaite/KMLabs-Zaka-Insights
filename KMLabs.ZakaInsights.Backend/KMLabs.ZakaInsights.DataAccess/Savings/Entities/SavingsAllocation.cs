using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Entities
{
    public class SavingsAllocation
    {
        public int Id { get; set; }

        public int CommitId { get; set; }
        public SavingsAllocationCommit Commit { get; set; } = null!;

        public int TargetId { get; set; }
        public SavingsTarget Target { get; set; } = null!;

        public string UserId { get; set; } = null!;

        [Encrypted]
        public decimal Amount { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
