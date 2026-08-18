using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class ReportsService : IReportsService
    {
        private const int MaximumHistoryPageSize = 24;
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
            int historyOffset,
            int historyLimit,
            CancellationToken ct = default)
        {
            var periods = await _budgetService.GetBudgetPeriodsAsync(ct);
            var selectedPeriod = FindSelectedPeriod(periods, budgetPeriodId, budgetMonth);
            var historyPeriods = includeHistory
                ? periods
                    .Skip(Math.Max(historyOffset, 0))
                    .Take(Math.Clamp(historyLimit, 1, MaximumHistoryPageSize))
                    .ToList()
                : [];
            var historyItems = historyPeriods.Count == 0
                ? []
                : await _budgetService.GetBudgetItemSpendSummariesAsync(
                    historyPeriods.Min(period => period.Month),
                    historyPeriods.Max(period => period.Month),
                    ct);
            IReadOnlyList<BudgetItemSpendSummary> selectedItemsSource = selectedPeriod == null
                ? []
                : historyItems
                    .Where(item => item.BudgetId == selectedPeriod.Id)
                    .Where(item => item.BudgetMonth.Date == selectedPeriod.Month.Date)
                    .ToList();
            var selectedPeriodIncludedInHistory = selectedPeriod != null && historyPeriods.Any(period =>
                period.Id == selectedPeriod.Id &&
                period.Month.Date == selectedPeriod.Month.Date);
            if (selectedPeriod != null && !selectedPeriodIncludedInHistory)
            {
                selectedItemsSource = await _budgetService.GetBudgetItemSpendSummariesAsync(
                    selectedPeriod.Month,
                    selectedPeriod.Month,
                    ct);
            }

            var itemsByPeriod = historyPeriods.ToDictionary(
                period => (period.Id, period.Month.Date),
                period => historyItems
                    .Where(item => item.BudgetId == period.Id)
                    .Where(item => item.BudgetMonth.Date == period.Month.Date)
                    .ToList());

            var selectedItems = selectedPeriod == null
                ? []
                : MapReportItems(selectedItemsSource
                    .Where(item => item.BudgetId == selectedPeriod.Id)
                    .Where(item => item.BudgetMonth.Date == selectedPeriod.Month.Date)
                    .ToList());
            var history = includeHistory
                ? historyPeriods
                    .Select(period => MapHistoryRow(
                        period,
                        itemsByPeriod.GetValueOrDefault((period.Id, period.Month.Date), [])))
                    .ToList()
                : [];

            return new BudgetReport(
                periods,
                selectedPeriod?.Id,
                selectedPeriod?.Month,
                selectedItems,
                history,
                periods.Count);
        }

        private static BudgetPeriodInfo? FindSelectedPeriod(
            IReadOnlyList<BudgetPeriodInfo> periods,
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
            IReadOnlyList<BudgetItemSpendSummary> items)
        {
            return items
                .Where(item => item.Target > 0m || item.Spent > 0m)
                .Select(MapReportItem)
                .OrderBy(row => GetStatusOrder(row.Status))
                .ThenByDescending(row => Math.Abs(row.Variance))
                .ThenBy(row => row.Name)
                .ToList();
        }

        private static BudgetReportItem MapReportItem(BudgetItemSpendSummary item)
        {
            var usagePercent = item.Target <= 0m
                ? item.Spent > 0m ? 100m : 0m
                : item.Spent / item.Target * 100m;

            return new BudgetReportItem(
                item.BudgetItemId,
                item.Name,
                item.Target,
                item.Spent,
                item.Spent - item.Target,
                usagePercent,
                GetBudgetSpendStatus(
                    item.Target,
                    item.Spent,
                    usagePercent,
                    item.IsMinimumAmount),
                item.IsMinimumAmount,
                $"{(item.IsMinimumAmount ? "Minimum" : "Maximum")} target · " +
                (string.IsNullOrWhiteSpace(item.TransactionCategoryName)
                    ? "Custom rules"
                    : $"Category: {item.TransactionCategoryName}"));
        }

        private static BudgetReportHistoryRow MapHistoryRow(
            BudgetPeriodInfo period,
            IReadOnlyList<BudgetItemSpendSummary> items)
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
