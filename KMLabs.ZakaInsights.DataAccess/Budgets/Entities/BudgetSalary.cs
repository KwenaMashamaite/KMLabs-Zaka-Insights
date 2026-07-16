using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class BudgetSalary
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        [Encrypted]
        public decimal Amount { get; set; }

        public int PayDay { get; set; }

        public DateTime FromMonth { get; set; }

        public DateTime ToMonth { get; set; }

        public bool IsCommitted { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public ICollection<Budget> Budgets { get; set; } = new List<Budget>();
    }
}
