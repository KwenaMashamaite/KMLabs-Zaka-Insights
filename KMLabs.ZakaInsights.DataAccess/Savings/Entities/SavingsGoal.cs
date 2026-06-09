namespace KMLabs.ZakaInsights.DataAccess.Savings.Entities
{
    public class SavingsGoal
    {
        public int Id { get; set; }

        public string UserId { get; set; } = null!;

        public string AccountNumber { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string Status { get; set; } = null!;

        public decimal TargetAmount { get; set; }

        public decimal OpeningBalance { get; set; }

        public decimal? ClosingBalance { get; set; }

        public bool AutoCommitAllocations { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime? CompletedAtUtc { get; set; }

        public DateTime TargetDate { get; set; }

        public ICollection<SavingsTarget> Targets { get; set; } = new List<SavingsTarget>();

        public ICollection<SavingsAllocationCommit> AllocationCommits { get; set; } = new List<SavingsAllocationCommit>();
    }
}
