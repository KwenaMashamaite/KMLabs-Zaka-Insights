using KMLabs.ZakaInsights.DataAccess.Rules;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Entities
{
    public sealed class BudgetRule
    {
        public int Id { get; set; }

        public int BudgetId { get; set; }

        public Budget Budget { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;

        public string? Provider { get; set; }

        public string? Category { get; set; }

        public string? DescriptionValue { get; set; }

        public DescriptionMatchType? DescriptionMatchType { get; set; }

        public string? Name { get; set; }
    }
}
