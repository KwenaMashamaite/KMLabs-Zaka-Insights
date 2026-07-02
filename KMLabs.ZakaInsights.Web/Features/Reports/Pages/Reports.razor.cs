using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Reports.Pages
{
    public partial class Reports
    {
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private readonly ApexCharts.ApexChartOptions<BudgetSpendingReportRow> budgetHealthChartOptions = ZakaApexChartOptions.Currency<BudgetSpendingReportRow>();

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private IReadOnlyList<Budget> budgets = [];
        private IReadOnlyList<BudgetSalary> salaries = [];
        private string? selectedSalaryKey;
        private ReportView selectedReportView = ReportView.Snapshot;
        private BudgetHealthView selectedHealthView = BudgetHealthView.Overspending;
        private bool isLoading;
        private string? errorMessage;

        private BudgetSalary? SelectedSalary => salaries.FirstOrDefault(salary => GetSalaryKey(salary) == selectedSalaryKey);

        private IReadOnlyList<Budget> PeriodBudgets => SelectedSalary == null
            ? []
            : budgets
                .Where(budget => budget.SalaryId == SelectedSalary.Id && budget.SalaryMonth == SelectedSalary.Month)
                .Where(budget => !budget.IsComponent)
                .OrderBy(budget => budget.IsSystemGenerated)
                .ThenBy(budget => budget.Name)
                .ToList();

        private IReadOnlyList<BudgetSpendingReportRow> ReportRows => PeriodBudgets
            .Where(budget => budget.Amount > 0m || budget.SpentAmount > 0m)
            .Select(ToReportRow)
            .OrderBy(row => row.StatusOrder)
            .ThenByDescending(row => Math.Abs(row.Variance))
            .ThenBy(row => row.Name)
            .ToList();

        private IReadOnlyList<BudgetSpendingReportRow> HealthChartRows => ReportRows
            .Where(row => row.Status == GetSelectedStatus(selectedHealthView))
            .OrderByDescending(GetHealthChartAmount)
            .ThenBy(row => row.Name)
            .Take(12)
            .ToList();

        private IReadOnlyList<BudgetStatusSummary> StatusSummaries =>
        [
            new("Overspending", OverspendingRows.Count, $"{FormatCurrency(OverspendingRows.Sum(row => Math.Max(row.Variance, 0m)))} over target", BudgetSpendStatus.Overspending),
            new("Going well", DoingOkayRows.Count, $"{FormatCurrency(DoingOkayRows.Sum(row => Math.Abs(Math.Min(row.Variance, 0m))))} healthy remaining", BudgetSpendStatus.DoingOkay),
            new("Underspending", UnderspendingRows.Count, $"{FormatCurrency(UnderspendingRows.Sum(row => Math.Abs(Math.Min(row.Variance, 0m))))} underused", BudgetSpendStatus.Underspending)
        ];

        private IReadOnlyList<BudgetSpendingReportRow> OverspendingRows => ReportRows
            .Where(row => row.Status == BudgetSpendStatus.Overspending)
            .ToList();

        private IReadOnlyList<BudgetSpendingReportRow> DoingOkayRows => ReportRows
            .Where(row => row.Status == BudgetSpendStatus.DoingOkay)
            .ToList();

        private IReadOnlyList<BudgetSpendingReportRow> UnderspendingRows => ReportRows
            .Where(row => row.Status == BudgetSpendStatus.Underspending)
            .ToList();

        private decimal TotalTarget => ReportRows.Sum(row => row.Target);

        private decimal TotalSpend => ReportRows.Sum(row => row.Spent);

        private decimal TotalVariance => TotalSpend - TotalTarget;

        private decimal OverallUsagePercent => TotalTarget <= 0m
            ? TotalSpend > 0m ? 100m : 0m
            : TotalSpend / TotalTarget * 100m;

        private BudgetSpendingReportRow? BiggestOverspend => OverspendingRows
            .OrderByDescending(row => row.Variance)
            .FirstOrDefault();

        private BudgetSpendingReportRow? BiggestUnderspend => UnderspendingRows
            .OrderBy(row => row.Variance)
            .FirstOrDefault();

        private string SpendingHeadline => TotalVariance switch
        {
            > 0m => $"Over budget by {FormatCurrency(TotalVariance)}",
            < 0m => $"Under budget by {FormatCurrency(Math.Abs(TotalVariance))}",
            _ => "Exactly on budget"
        };

        private string SpendingNarrative
        {
            get
            {
                if (ReportRows.Count == 0)
                {
                    return "No budget activity is available for this period yet.";
                }

                var parts = new List<string>
                {
                    $"{FormatCurrency(TotalSpend)} spent against {FormatCurrency(TotalTarget)} planned.",
                    $"{OverspendingRows.Count} over, {DoingOkayRows.Count} on track, {UnderspendingRows.Count} under."
                };

                if (BiggestOverspend is not null)
                {
                    parts.Add($"Biggest pressure: {BiggestOverspend.Name} at {FormatCurrency(BiggestOverspend.Variance)} over.");
                }
                else if (BiggestUnderspend is not null)
                {
                    parts.Add($"Largest unused allocation: {BiggestUnderspend.Name} with {FormatCurrency(Math.Abs(BiggestUnderspend.Variance))} remaining.");
                }

                return string.Join(" ", parts);
            }
        }

        private string SelectedPeriodLabel => SelectedSalary == null
            ? "No budget period selected"
            : $"{FormatDate(SelectedSalary.PeriodStartDate)} - {FormatDate(SelectedSalary.PeriodEndDate)}";

        private IReadOnlyList<BudgetSpendingReportRow> PriorityRows => OverspendingRows.Count > 0
            ? OverspendingRows.Take(5).ToList()
            : UnderspendingRows.Take(5).ToList();

        private string PriorityHeading => OverspendingRows.Count > 0
            ? "Needs attention"
            : "Largest remaining allocation";

        private string ActiveHealthTitle => selectedHealthView switch
        {
            BudgetHealthView.Overspending => "Where you are overspending",
            BudgetHealthView.GoingWell => "Where things are going well",
            _ => "Where you are underspending"
        };

        private string ActiveHealthSummary => selectedHealthView switch
        {
            BudgetHealthView.Overspending => "Budgets consuming more than their allocation",
            BudgetHealthView.GoingWell => "Budgets close to plan without crossing the target",
            _ => "Budgets with large unused allocations"
        };

        private string ActiveHealthSeriesName => selectedHealthView switch
        {
            BudgetHealthView.Overspending => "Overspend",
            BudgetHealthView.GoingWell => "Healthy remaining",
            _ => "Underused"
        };

        protected override async Task OnInitializedAsync()
        {
            await LoadReportsAsync();
        }

        private async Task LoadReportsAsync()
        {
            isLoading = true;
            errorMessage = null;

            try
            {
                salaries = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetSalary>>("api/budgets/salaries");
                budgets = await ZakaInsightsClient.GetAsync<IReadOnlyList<Budget>>("api/budgets");
                selectedSalaryKey = GetNullableSalaryKey(GetDefaultSalary());
            }
            catch (Exception ex)
            {
                salaries = [];
                budgets = [];
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
            }
        }

        private Task OnSalaryPeriodChanged(string? value)
        {
            selectedSalaryKey = value;
            return Task.CompletedTask;
        }

        private BudgetSalary? GetDefaultSalary()
        {
            var today = DateTime.Today;
            return salaries.FirstOrDefault(salary =>
                    salary.PeriodStartDate.Date <= today &&
                    today <= salary.PeriodEndDate.Date) ??
                salaries.FirstOrDefault();
        }

        private static BudgetSpendingReportRow ToReportRow(Budget budget)
        {
            var target = budget.Amount;
            var spent = budget.SpentAmount;
            var variance = spent - target;
            var usagePercent = target <= 0m
                ? spent > 0m ? 100m : 0m
                : spent / target * 100m;
            var status = GetBudgetSpendStatus(target, spent, usagePercent);

            return new BudgetSpendingReportRow(
                budget.Name,
                target,
                spent,
                variance,
                usagePercent,
                status,
                budget.IsSystemGenerated
                    ? "Unallocated spend"
                    : string.IsNullOrWhiteSpace(budget.TransactionCategoryName)
                        ? "Custom rules"
                        : $"Category: {budget.TransactionCategoryName}");
        }

        private static BudgetSpendStatus GetBudgetSpendStatus(decimal target, decimal spent, decimal usagePercent)
        {
            if (spent > target)
            {
                return BudgetSpendStatus.Overspending;
            }

            if (usagePercent < 80m)
            {
                return BudgetSpendStatus.Underspending;
            }

            return BudgetSpendStatus.DoingOkay;
        }

        private static string GetVarianceClass(decimal variance)
        {
            return variance switch
            {
                > 0m => "report-variance-over",
                < 0m => "report-variance-under",
                _ => "report-variance-even"
            };
        }

        private static string GetStatusClass(BudgetSpendStatus status)
        {
            return status switch
            {
                BudgetSpendStatus.Overspending => "report-status-over",
                BudgetSpendStatus.DoingOkay => "report-status-ok",
                _ => "report-status-under"
            };
        }

        private static string GetStatusLabel(BudgetSpendStatus status)
        {
            return status switch
            {
                BudgetSpendStatus.Overspending => "Overspending",
                BudgetSpendStatus.DoingOkay => "Going well",
                _ => "Underspending"
            };
        }

        private static string GetRowInsight(BudgetSpendingReportRow row)
        {
            return row.Status switch
            {
                BudgetSpendStatus.Overspending => $"{FormatCurrency(row.Variance)} above target",
                BudgetSpendStatus.DoingOkay => row.Variance == 0m
                    ? "Exactly on target"
                    : $"{FormatCurrency(Math.Abs(row.Variance))} still available",
                _ => $"{FormatCurrency(Math.Abs(row.Variance))} below target"
            };
        }

        private static BudgetSpendStatus GetSelectedStatus(BudgetHealthView view)
        {
            return view switch
            {
                BudgetHealthView.Overspending => BudgetSpendStatus.Overspending,
                BudgetHealthView.GoingWell => BudgetSpendStatus.DoingOkay,
                _ => BudgetSpendStatus.Underspending
            };
        }

        private static decimal GetHealthChartAmount(BudgetSpendingReportRow row)
        {
            return row.Status == BudgetSpendStatus.Overspending
                ? Math.Max(row.Variance, 0m)
                : Math.Abs(Math.Min(row.Variance, 0m));
        }

        private static string GetUsageWidth(decimal usagePercent)
        {
            var width = Math.Clamp(usagePercent, 0m, 140m);
            return $"{width:0.##}%";
        }

        private static string? GetNullableSalaryKey(BudgetSalary? salary)
        {
            return salary == null ? null : GetSalaryKey(salary.Id, salary.Month);
        }

        private static string GetSalaryKey(BudgetSalary salary)
        {
            return GetSalaryKey(salary.Id, salary.Month);
        }

        private static string GetSalaryKey(int salaryId, DateTime month)
        {
            return $"{salaryId}:{month.Year:D4}-{month.Month:D2}";
        }

        private static string FormatSalaryPeriod(BudgetSalary salary)
        {
            return $"{salary.Month:MMMM yyyy} ({FormatDate(salary.PeriodStartDate)} - {FormatDate(salary.PeriodEndDate)})";
        }

        private static string FormatDate(DateTime value)
        {
            return value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string FormatCurrency(decimal value)
        {
            return value.ToString("C", CurrencyCulture);
        }

        private static string FormatSignedCurrency(decimal value)
        {
            var amount = Math.Abs(value).ToString("C", CurrencyCulture);
            return value switch
            {
                > 0m => $"+{amount}",
                < 0m => $"-{amount}",
                _ => amount
            };
        }

        private static string FormatPercent(decimal value)
        {
            return $"{value:N1}%";
        }

        private enum BudgetSpendStatus
        {
            Overspending,
            DoingOkay,
            Underspending
        }

        private enum ReportView
        {
            Snapshot,
            Analysis,
            Details
        }

        private enum BudgetHealthView
        {
            Overspending,
            GoingWell,
            Underspending
        }

        private sealed record BudgetStatusSummary(
            string Label,
            int Count,
            string Detail,
            BudgetSpendStatus Status);

        private sealed record BudgetSpendingReportRow(
            string Name,
            decimal Target,
            decimal Spent,
            decimal Variance,
            decimal UsagePercent,
            BudgetSpendStatus Status,
            string Basis)
        {
            public int StatusOrder => Status switch
            {
                BudgetSpendStatus.Overspending => 0,
                BudgetSpendStatus.DoingOkay => 1,
                _ => 2
            };
        }
    }
}
