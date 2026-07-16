using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class Budget
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Icon { get; set; } = string.Empty;

        [Encrypted]
        public decimal Amount { get; set; }

        public bool IsSystemGenerated { get; set; }

        public bool IsRecurring { get; set; }

        public int? SalaryId { get; set; }

        public BudgetSalary? Salary { get; set; }

        public DateTime? SalaryMonth { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public int? TransactionCategoryId { get; set; }

        public string? TransactionCategoryName { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public ICollection<BudgetRule> Rules { get; set; } = new List<BudgetRule>();

        public ICollection<BudgetComponent> Components { get; set; } = new List<BudgetComponent>();

        public ICollection<BudgetComponent> ParentComponents { get; set; } = new List<BudgetComponent>();
    }
}
