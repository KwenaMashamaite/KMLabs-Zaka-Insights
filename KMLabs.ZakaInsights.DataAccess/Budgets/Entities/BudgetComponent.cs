namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class BudgetComponent
    {
        public int Id { get; set; }

        public int ParentBudgetItemId { get; set; }

        public BudgetItem ParentBudgetItem { get; set; } = null!;

        public int ChildBudgetItemId { get; set; }

        public BudgetItem ChildBudgetItem { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;

        public bool IsExcluded { get; set; }
    }
}
