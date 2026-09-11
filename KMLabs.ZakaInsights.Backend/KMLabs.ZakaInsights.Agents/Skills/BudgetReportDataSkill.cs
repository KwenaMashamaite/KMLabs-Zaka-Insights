using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Skills
{
    /// <summary>
    /// Exposes the frozen budget-report facts through section-oriented AI tools.
    /// </summary>
    internal sealed class BudgetReportDataSkill
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly BudgetAnalysisInput _input;

        public BudgetReportDataSkill(BudgetAnalysisInput input)
        {
            _input = input;
        }

        public IReadOnlyList<AIFunction> GetTools()
        {
            return
            [
                AIFunctionFactory.Create(GetBudgetOverview),
                AIFunctionFactory.Create(GetCategoryPerformance),
                AIFunctionFactory.Create(GetSpendingPatterns),
                AIFunctionFactory.Create(GetComparisonHistory),
                AIFunctionFactory.Create(GetSavingsProgress)
            ];
        }

        [Description(
            "Gets the report-period overview facts: income, budget, spending, variance, remaining cash, " +
            "cash retention and transaction count. Use when a report section needs the overall financial position.")]
        private string GetBudgetOverview()
        {
            return Serialize(new
            {
                _input.PeriodLabel,
                _input.Income,
                _input.TotalBudget,
                _input.TotalSpend,
                _input.Variance,
                _input.CashRemaining,
                _input.CashRetentionPercentage,
                _input.TransactionCount
            });
        }

        [Description(
            "Gets every budget category with its target type, status, budget, actual spending, variance, " +
            "usage, share of spend, transaction count, largest transactions and subcategories. " +
            "Use when a section needs category performance, budget realism, concentration or possible drivers.")]
        private string GetCategoryPerformance()
        {
            return Serialize(_input.Categories);
        }

        [Description(
            "Gets the highest-spend days, spending across the beginning, middle and end of the period, " +
            "and repeated transaction-description groups. Use when a section needs timing, concentration " +
            "or repeated-spending evidence.")]
        private string GetSpendingPatterns()
        {
            return Serialize(new
            {
                _input.HighestSpendDays,
                _input.PeriodSegments,
                _input.RepeatedSpendingGroups
            });
        }

        [Description(
            "Gets every available previous report period and its supplied budget, spending, variance and " +
            "movement relative to the current period. Use when a section needs comparison or trend context.")]
        private string GetComparisonHistory()
        {
            return Serialize(_input.PreviousPeriods);
        }

        [Description(
            "Gets savings-goal progress when the optional savings section was included in the report. " +
            "The availability flag distinguishes unavailable savings data from an empty goal list.")]
        private string GetSavingsProgress()
        {
            return Serialize(new
            {
                Available = _input.SavingsDataAvailable,
                Goals = _input.SavingsDataAvailable
                    ? _input.SavingsGoals
                    : (IReadOnlyList<BudgetAnalysisSavingsGoal>)Array.Empty<BudgetAnalysisSavingsGoal>()
            });
        }

        private static string Serialize<T>(T value)
        {
            return JsonSerializer.Serialize(value, JsonOptions);
        }
    }
}
