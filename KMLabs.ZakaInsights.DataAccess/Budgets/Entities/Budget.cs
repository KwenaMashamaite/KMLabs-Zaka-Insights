using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class Budget
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        [Encrypted]
        public decimal Amount { get; set; }

        public int PayDay { get; set; }

        public DateTime FromMonth { get; set; }

        public DateTime ToMonth { get; set; }

        public bool IsCommitted { get; set; }

        /// <summary>
        /// Gets or sets whether the budget period has been finalized and made read-only.
        /// </summary>
        public bool IsFinalized { get; set; }

        /// <summary>
        /// Gets or sets when the budget period was finalized in UTC.
        /// </summary>
        public DateTime? FinalizedAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public ICollection<BudgetItem> BudgetItems { get; set; } = new List<BudgetItem>();
    }
}
