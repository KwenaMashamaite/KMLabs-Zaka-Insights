using System.Text.Json.Serialization;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetTransaction(
        string Provider,
        DateTime Date,
        string Description,
        string Category,
        decimal Amount,
        string? AccountNumber = null,
        bool IsMoneyIn = false,
        string? Name = null)
    {
        /// <summary>Gets the source transaction when ledger details were requested.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ZInTransaction? LedgerTransaction { get; init; }
    }
}
