using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Entities
{
    public class SavingsTarget
    {
        public int Id { get; set; }

        public int GoalId { get; set; }
        public SavingsGoal Goal { get; set; } = null!;

        public string UserId { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string AccountNumber { get; set; } = null!;

        [Encrypted]
        public decimal TargetAmount { get; set; }

        public DateTime TargetDate { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public ICollection<SavingsAllocation> Allocations { get; set; } = new List<SavingsAllocation>();
    }
}
