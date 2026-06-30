namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class BudgetComponent
    {
        public int Id { get; set; }

        public int ParentBudgetId { get; set; }

        public Budget ParentBudget { get; set; } = null!;

        public int ChildBudgetId { get; set; }

        public Budget ChildBudget { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;

        public bool IsExcluded { get; set; }
    }
}
