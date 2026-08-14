using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class ReportsService : IReportsService
    {
        private readonly IBudgetService _budgetService;

        /// <summary>
        /// Creates a new reports service.
        /// </summary>
        /// <param name="budgetService">The service that exposes budget periods and item calculations.</param>
        public ReportsService(IBudgetService budgetService)
        {
            _budgetService = budgetService;
        }

        /// <inheritdoc />
        public async Task<BudgetReport> GetBudgetReportAsync(
            int? budgetPeriodId,
            DateTime? budgetMonth,
            bool includeHistory,
            CancellationToken ct = default)
        {
            var periods = await _budgetService.GetBudgetsAsync(ct);
            var selectedPeriod = FindSelectedPeriod(periods, budgetPeriodId, budgetMonth);
            var items = includeHistory
                ? await _budgetService.GetBudgetItemsAsync(ct)
                : selectedPeriod == null
                    ? []
                    : await _budgetService.GetBudgetItemsAsync(
                        selectedPeriod.Month,
                        name: null,
                        ct);
            var itemsByPeriod = periods.ToDictionary(
                period => period.Id,
                period => GetReportableBudgetItems(items, period));

            var selectedItems = selectedPeriod == null
                ? []
                : MapReportItems(itemsByPeriod[selectedPeriod.Id]);
            var history = includeHistory
                ? periods
                    .Select(period => MapHistoryRow(
                        period,
                        itemsByPeriod.GetValueOrDefault(period.Id, [])))
                    .ToList()
                : [];

            return new BudgetReport(
                periods,
                selectedPeriod?.Id,
                selectedPeriod?.Month,
                selectedItems,
                history);
        }

        private static IReadOnlyList<BudgetItem> GetReportableBudgetItems(
            IReadOnlyList<BudgetItem> items,
            Budget period)
        {
            return items
                .Where(item => item.BudgetId == period.Id)
                .Where(item => item.BudgetMonth?.Date == period.Month.Date)
                .Where(IsReportable)
                .Where(item => item.Amount > 0m || item.SpentAmount > 0m)
                .ToList();
        }

        private static Budget? FindSelectedPeriod(
            IReadOnlyList<Budget> periods,
            int? budgetPeriodId,
            DateTime? budgetMonth)
        {
            if (budgetPeriodId.HasValue)
            {
                var requestedPeriod = periods.FirstOrDefault(period =>
                    period.Id == budgetPeriodId.Value &&
                    (!budgetMonth.HasValue ||
                     period.Month.Date == budgetMonth.Value.Date));

                if (requestedPeriod != null)
                {
                    return requestedPeriod;
                }
            }

            var today = DateTime.Today;
            return periods.FirstOrDefault(period =>
                    period.PeriodStartDate.Date <= today &&
                    today <= period.PeriodEndDate.Date) ??
                periods.FirstOrDefault();
        }

        private static IReadOnlyList<BudgetReportItem> MapReportItems(
            IReadOnlyList<BudgetItem> items)
        {
            return items
                .Select(MapReportItem)
                .OrderBy(row => GetStatusOrder(row.Status))
                .ThenByDescending(row => Math.Abs(row.Variance))
                .ThenBy(row => row.Name)
                .ToList();
        }

        private static BudgetReportItem MapReportItem(BudgetItem item)
        {
            var usagePercent = item.Amount <= 0m
                ? item.SpentAmount > 0m ? 100m : 0m
                : item.SpentAmount / item.Amount * 100m;

            return new BudgetReportItem(
                item.Id,
                item.Name,
                item.Amount,
                item.SpentAmount,
                item.SpentAmount - item.Amount,
                usagePercent,
                GetBudgetSpendStatus(
                    item.Amount,
                    item.SpentAmount,
                    usagePercent,
                    item.IsMinimumAmount),
                item.IsMinimumAmount,
                $"{(item.IsMinimumAmount ? "Minimum" : "Maximum")} target · " +
                (string.IsNullOrWhiteSpace(item.TransactionCategoryName)
                    ? "Custom rules"
                    : $"Category: {item.TransactionCategoryName}"));
        }

        private static BudgetReportHistoryRow MapHistoryRow(
            Budget period,
            IReadOnlyList<BudgetItem> items)
        {
            var reportItems = MapReportItems(items);
            var target = reportItems.Sum(item => item.Target);
            var spent = reportItems.Sum(item => item.Spent);
            var usagePercent = target <= 0m
                ? spent > 0m ? 100m : 0m
                : spent / target * 100m;

            return new BudgetReportHistoryRow(
                period.Id,
                period.Month,
                period.PeriodStartDate,
                period.PeriodEndDate,
                target,
                spent,
                spent - target,
                usagePercent,
                reportItems.Count,
                GetBudgetSpendStatus(target, spent, usagePercent, isMinimumAmount: false));
        }

        private static bool IsReportable(BudgetItem item)
        {
            return !item.IsSystemGenerated && !item.IsComponent;
        }

        private static BudgetReportStatus GetBudgetSpendStatus(
            decimal target,
            decimal spent,
            decimal usagePercent,
            bool isMinimumAmount)
        {
            if (isMinimumAmount)
            {
                return spent < target
                    ? BudgetReportStatus.TargetNotMet
                    : BudgetReportStatus.DoingOkay;
            }

            if (spent > target)
            {
                return BudgetReportStatus.Overspending;
            }

            return usagePercent < 80m
                ? BudgetReportStatus.Underspending
                : BudgetReportStatus.DoingOkay;
        }

        private static int GetStatusOrder(BudgetReportStatus status)
        {
            return status switch
            {
                BudgetReportStatus.TargetNotMet => 0,
                BudgetReportStatus.Overspending => 1,
                BudgetReportStatus.DoingOkay => 2,
                _ => 3
            };
        }
    }
}
