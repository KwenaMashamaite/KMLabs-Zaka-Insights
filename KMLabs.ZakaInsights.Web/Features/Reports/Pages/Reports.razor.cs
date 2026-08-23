using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;
using BudgetHistoryReportRow = KMLabs.ZakaInsights.DTOs.Budgets.BudgetReportHistoryRow;
using BudgetReportItem = KMLabs.ZakaInsights.DTOs.Budgets.BudgetReportItem;
using BudgetSpendStatus = KMLabs.ZakaInsights.DTOs.Budgets.BudgetReportStatus;
using BudgetSpendingReportRow = KMLabs.ZakaInsights.DTOs.Budgets.BudgetReportItem;

namespace KMLabs.ZakaInsights.Web.Features.Reports.Pages
{
    public partial class Reports
    {
        private const int HistoryPageSize = 12;
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private readonly ApexCharts.ApexChartOptions<BudgetSpendingReportRow> budgetHealthChartOptions = ZakaApexChartOptions.Currency<BudgetSpendingReportRow>();
        private readonly ApexCharts.ApexChartOptions<BudgetHistoryReportRow> budgetHistoryChartOptions = CreateBudgetHistoryChartOptions();

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        private IReadOnlyList<BudgetReportItem> budgets = [];
        private IReadOnlyList<BudgetPeriodInfo> salaries = [];
        private IReadOnlyList<BudgetHistoryReportRow> budgetHistoryRows = [];
        private int budgetHistoryTotalCount;
        private string? selectedSalaryKey;
        private ReportView selectedReportView = ReportView.Snapshot;
        private BudgetHealthView selectedHealthView = BudgetHealthView.Overspending;
        private bool isLoading;
        private bool isLoadingMoreHistory;
        private string? errorMessage;
        private BudgetHistorySubView budgetHistorySubView = BudgetHistorySubView.Table;
        private AnalysisSubView analysisSubView = AnalysisSubView.Analysis;

        private BudgetPeriodInfo? SelectedSalary => salaries.FirstOrDefault(salary => GetSalaryKey(salary) == selectedSalaryKey);

        private IReadOnlyList<BudgetSpendingReportRow> ReportRows => budgets;

        private IReadOnlyList<BudgetSpendingReportRow> HealthChartRows => ReportRows
            .Where(row => row.Status == GetSelectedStatus(selectedHealthView))
            .OrderByDescending(GetHealthChartAmount)
            .ThenBy(row => row.Name)
            .Take(12)
            .ToList();

        private IReadOnlyList<BudgetHistoryReportRow> BudgetHistoryRows => budgetHistoryRows;

        private bool HasMoreBudgetHistory => BudgetHistoryRows.Count < budgetHistoryTotalCount;

        private IReadOnlyList<BudgetHistoryReportRow> BudgetHistoryChartRows => BudgetHistoryRows
            .OrderBy(row => row.PeriodStartDate)
            .ToList();

        private IReadOnlyList<BudgetStatusSummary> StatusSummaries =>
        [
            new(GetSelectedPeriodStatusLabel(BudgetSpendStatus.Overspending), OverspendingRows.Count, GetStatusSummaryDetail(BudgetSpendStatus.Overspending), BudgetSpendStatus.Overspending),
            new(GetSelectedPeriodStatusLabel(BudgetSpendStatus.DoingOkay), DoingOkayRows.Count, GetStatusSummaryDetail(BudgetSpendStatus.DoingOkay), BudgetSpendStatus.DoingOkay),
            new(GetSelectedPeriodStatusLabel(BudgetSpendStatus.TargetNotMet), TargetNotMetRows.Count, GetStatusSummaryDetail(BudgetSpendStatus.TargetNotMet), BudgetSpendStatus.TargetNotMet),
            new(GetSelectedPeriodStatusLabel(BudgetSpendStatus.Underspending), UnderspendingRows.Count, GetStatusSummaryDetail(BudgetSpendStatus.Underspending), BudgetSpendStatus.Underspending)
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

        private IReadOnlyList<BudgetSpendingReportRow> TargetNotMetRows => ReportRows
            .Where(row => row.Status == BudgetSpendStatus.TargetNotMet)
            .ToList();

        private decimal TotalTarget => ReportRows.Sum(row => row.Target);

        private decimal TotalSpend => ReportRows.Sum(row => row.Spent);

        private decimal TotalVariance => TotalSpend - TotalTarget;

        private decimal OverallUsagePercent => TotalTarget <= 0m
            ? TotalSpend > 0m ? 100m : 0m
            : TotalSpend / TotalTarget * 100m;

        private decimal TotalOverspentAmount => ReportRows
            .Where(row => row.Variance > 0m)
            .Sum(row => row.Variance);

        private decimal TotalUnderspentAmount => ReportRows
            .Where(row => !row.IsMinimumAmount && row.Variance < 0m)
            .Sum(row => Math.Abs(row.Variance));

        private decimal NetCoverageAmount => TotalUnderspentAmount - TotalOverspentAmount;

        private decimal TargetShortfallAmount => TargetNotMetRows
            .Sum(row => Math.Abs(Math.Min(row.Variance, 0m)));

        private int OverspentCoverageCount => ReportRows.Count(row => row.Variance > 0m);

        private int UnderspentCoverageCount => ReportRows.Count(row => !row.IsMinimumAmount && row.Variance < 0m);

        private string CoverageOverspentLabel => IsSelectedPeriodCurrent ? "Total over target" : "Total overspent";

        private string CoverageUnderspentLabel => IsSelectedPeriodCurrent ? "Total under target" : "Total underspent";

        private string CoverageNetCaption => NetCoverageAmount switch
        {
            > 0m => IsSelectedPeriodCurrent ? "left after covering overages" : "left after covering overspending",
            < 0m => IsSelectedPeriodCurrent ? "overage still uncovered" : "overspending still uncovered",
            _ => "overspending fully covered"
        };

        private string GetCoverageNetClass => NetCoverageAmount switch
        {
            > 0m => "report-variance-under",
            < 0m => "report-variance-over",
            _ => "report-variance-even"
        };

        private decimal BudgetHistoryTotalTarget => BudgetHistoryRows.Sum(row => row.Target);

        private decimal BudgetHistoryTotalSpend => BudgetHistoryRows.Sum(row => row.Spent);

        private decimal BudgetHistoryAverageUsagePercent => BudgetHistoryRows.Count == 0
            ? 0m
            : BudgetHistoryRows.Average(row => row.UsagePercent);

        private bool IsSelectedPeriodCurrent => SelectedSalary != null && IsPeriodCurrent(SelectedSalary.PeriodStartDate, SelectedSalary.PeriodEndDate);

        private string BudgetPlanCaption => IsSelectedPeriodCurrent
            ? "Planned across active budgets"
            : "Planned across budgets in this completed period";

        private string BudgetTrackingCaption => IsSelectedPeriodCurrent
            ? $"{ReportRows.Count:N0} active budgets tracked"
            : $"{ReportRows.Count:N0} budgets tracked";

        private string BudgetCountLabel => IsSelectedPeriodCurrent ? "active budgets" : "budgets tracked";

        private BudgetSpendStatus OverallStatus => OverspendingRows.Count > 0
            ? BudgetSpendStatus.Overspending
            : TargetNotMetRows.Count > 0
            ? BudgetSpendStatus.TargetNotMet
            : UnderspendingRows.Count > 0
            ? BudgetSpendStatus.Underspending
            : BudgetSpendStatus.DoingOkay;

        private string OverallHealthTitle => IsSelectedPeriodCurrent
            ? OverallStatus switch
            {
                BudgetSpendStatus.Overspending => "Needs attention",
                BudgetSpendStatus.TargetNotMet => "Targets need attention",
                BudgetSpendStatus.Underspending => "Room to adjust",
                _ => "On track"
            }
            : OverallStatus switch
            {
                BudgetSpendStatus.Overspending => "Overspent",
                BudgetSpendStatus.TargetNotMet => "Targets missed",
                BudgetSpendStatus.Underspending => "Underspent",
                _ => "Went well"
            };

        private string OverallHealthDetail => IsSelectedPeriodCurrent
            ? OverallStatus switch
            {
                BudgetSpendStatus.Overspending => $"{OverspendingRows.Count:N0} overspending budget{(OverspendingRows.Count == 1 ? string.Empty : "s")}",
                BudgetSpendStatus.TargetNotMet => $"{TargetNotMetRows.Count:N0} minimum target{(TargetNotMetRows.Count == 1 ? string.Empty : "s")} still to reach",
                BudgetSpendStatus.Underspending => $"{UnderspendingRows.Count:N0} budget{(UnderspendingRows.Count == 1 ? string.Empty : "s")} have unused allocation",
                _ => "Your active budgets are close to plan"
            }
            : OverallStatus switch
            {
                BudgetSpendStatus.Overspending => $"{OverspendingRows.Count:N0} budget{(OverspendingRows.Count == 1 ? string.Empty : "s")} overspent",
                BudgetSpendStatus.TargetNotMet => $"{TargetNotMetRows.Count:N0} minimum target{(TargetNotMetRows.Count == 1 ? string.Empty : "s")} missed",
                BudgetSpendStatus.Underspending => $"{UnderspendingRows.Count:N0} budget{(UnderspendingRows.Count == 1 ? string.Empty : "s")} underspent",
                _ => "Your budgets stayed close to plan"
            };

        private string SelectedPeriodLabel => SelectedSalary == null
            ? "No budget period selected"
            : $"{FormatDate(SelectedSalary.PeriodStartDate)} - {FormatDate(SelectedSalary.PeriodEndDate)}";

        private IReadOnlyList<BudgetSpendingReportRow> PriorityRows => TargetNotMetRows.Count > 0
            ? TargetNotMetRows.Take(5).ToList()
            : OverspendingRows.Count > 0
            ? OverspendingRows.Take(5).ToList()
            : UnderspendingRows.Take(5).ToList();

        private string PriorityHeading => IsSelectedPeriodCurrent
            ? TargetNotMetRows.Count > 0
                ? "Targets not met"
                : OverspendingRows.Count > 0
                ? "Needs attention"
                : "Largest remaining allocation"
            : TargetNotMetRows.Count > 0
                ? "Targets missed"
                : OverspendingRows.Count > 0
                ? "Largest overspends"
                : "Largest underspends";

        private string PriorityTitle => IsSelectedPeriodCurrent ? "What to look at next" : "What happened";

        private string ActiveHealthTitle => IsSelectedPeriodCurrent
            ? selectedHealthView switch
            {
                BudgetHealthView.Overspending => "Where you are overspending",
                BudgetHealthView.GoingWell => "Where things are going well",
                BudgetHealthView.TargetsNotMet => "Where minimum targets were missed",
                _ => "Where you are underspending"
            }
            : selectedHealthView switch
            {
                BudgetHealthView.Overspending => "Where you overspent",
                BudgetHealthView.GoingWell => "Where things went well",
                BudgetHealthView.TargetsNotMet => "Where minimum targets were missed",
                _ => "Where you underspent"
            };

        private string ActiveHealthSeriesName => selectedHealthView switch
        {
            BudgetHealthView.Overspending => "Overspend",
            BudgetHealthView.GoingWell => IsSelectedPeriodCurrent ? "Healthy remaining" : "Under target",
            BudgetHealthView.TargetsNotMet => "Target shortfall",
            _ => "Underused"
        };

        private string HealthChartKey => $"{selectedSalaryKey}:{selectedHealthView}";

        private string BudgetHistoryChartKey => $"history:{BudgetHistoryRows.Count}:{BudgetHistoryTotalTarget}:{BudgetHistoryTotalSpend}";

        private void SetBudgetHistorySubView(BudgetHistorySubView view)
        {
            budgetHistorySubView = view;
        }

        private async Task SetReportViewAsync(ReportView view)
        {
            selectedReportView = view;
            if (view == ReportView.History && budgetHistoryRows.Count == 0)
            {
                await LoadReportsAsync(
                    SelectedSalary?.Id,
                    SelectedSalary?.Month,
                    includeHistory: true);
            }
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadReportsAsync();
        }

        private async Task LoadReportsAsync()
        {
            await LoadReportsAsync(null, null, includeHistory: false);
        }

        private async Task LoadReportsAsync(
            int? budgetPeriodId,
            DateTime? budgetMonth,
            bool includeHistory,
            int historyOffset = 0,
            bool appendHistory = false)
        {
            if (appendHistory)
            {
                isLoadingMoreHistory = true;
            }
            else
            {
                isLoading = true;
            }

            errorMessage = null;

            try
            {
                var query = new List<string>();
                if (budgetPeriodId.HasValue)
                {
                    query.Add($"budgetPeriodId={budgetPeriodId.Value}");
                }

                if (budgetMonth.HasValue)
                {
                    query.Add($"budgetMonth={Uri.EscapeDataString(budgetMonth.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))}");
                }

                if (includeHistory)
                {
                    query.Add("includeHistory=true");
                    query.Add($"historyOffset={Math.Max(historyOffset, 0)}");
                    query.Add($"historyLimit={HistoryPageSize}");
                }

                var endpoint = query.Count == 0
                    ? "api/reports/budgets"
                    : $"api/reports/budgets?{string.Join("&", query)}";
                var report = await ZakaInsightsClient.GetAsync<BudgetReport>(endpoint);

                salaries = report.Periods;
                budgets = report.SelectedPeriodItems;
                if (report.SelectedPeriodId.HasValue && report.SelectedPeriodMonth.HasValue)
                {
                    selectedSalaryKey = GetSalaryKey(
                        report.SelectedPeriodId.Value,
                        report.SelectedPeriodMonth.Value);
                }

                if (includeHistory)
                {
                    budgetHistoryTotalCount = report.HistoryTotalCount;
                    budgetHistoryRows = appendHistory
                        ? budgetHistoryRows
                            .Concat(report.History)
                            .GroupBy(row => (row.BudgetId, row.Month.Date))
                            .Select(group => group.First())
                            .OrderByDescending(row => row.PeriodStartDate)
                            .ToList()
                        : report.History;
                }
            }
            catch (Exception ex)
            {
                if (!appendHistory)
                {
                    budgets = [];
                }

                errorMessage = ex.Message;
            }
            finally
            {
                if (appendHistory)
                {
                    isLoadingMoreHistory = false;
                }
                else
                {
                    isLoading = false;
                }
            }
        }

        private async Task LoadOlderHistoryAsync()
        {
            if (!HasMoreBudgetHistory || isLoadingMoreHistory)
            {
                return;
            }

            await LoadReportsAsync(
                SelectedSalary?.Id,
                SelectedSalary?.Month,
                includeHistory: true,
                historyOffset: BudgetHistoryRows.Count,
                appendHistory: true);
        }

        private async Task OnSalaryPeriodChanged(string? value)
        {
            selectedSalaryKey = value;
            if (!TryParseSalaryKey(value, out var budgetPeriodId, out var budgetMonth))
            {
                budgets = [];
                return;
            }

            await LoadReportsAsync(
                budgetPeriodId,
                budgetMonth,
                includeHistory: false);
        }

        private static ApexCharts.ApexChartOptions<BudgetHistoryReportRow> CreateBudgetHistoryChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<BudgetHistoryReportRow>();
            options.Chart = new ApexCharts.Chart
            {
                Toolbar = new ApexCharts.Toolbar
                {
                    Show = false
                }
            };
            options.Stroke = new ApexCharts.Stroke
            {
                Curve = ApexCharts.Curve.Smooth,
                Width = 3
            };
            options.Markers = new ApexCharts.Markers
            {
                Size = 4
            };
            options.Xaxis = new ApexCharts.XAxis
            {
                Title = new ApexCharts.AxisTitle
                {
                    Text = "Budget period"
                }
            };
            options.Yaxis =
            [
                new ApexCharts.YAxis
                {
                    Title = new ApexCharts.AxisTitle
                    {
                        Text = "Amount (R)"
                    }
                }
            ];

            return options;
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

        private string GetReportViewButtonClass(ReportView view)
        {
            return selectedReportView == view ? "active-view-button" : string.Empty;
        }

        private string GetBudgetHistoryViewButtonClass(BudgetHistorySubView view)
        {
            return budgetHistorySubView == view ? "active-view-button" : string.Empty;
        }

        private void SetAnalysisSubView(AnalysisSubView view)
        {
            analysisSubView = view;
        }

        private string GetAnalysisSubViewButtonClass(AnalysisSubView view)
        {
            return analysisSubView == view ? "active-view-button" : string.Empty;
        }

        private void NavigateToBudgetPeriod(BudgetHistoryReportRow row)
        {
            var query = new Dictionary<string, object?>
            {
                ["budgetPeriodId"] = row.BudgetId
            };

            NavigationManager.NavigateTo(
                NavigationManager.GetUriWithQueryParameters("/budgets", query));
        }

        private void NavigateToBudgetItem(BudgetSpendingReportRow row)
        {
            if (SelectedSalary == null)
            {
                return;
            }

            var query = new Dictionary<string, object?>
            {
                ["budgetPeriodId"] = SelectedSalary.Id,
                ["budgetItemId"] = row.BudgetItemId
            };

            NavigationManager.NavigateTo(
                NavigationManager.GetUriWithQueryParameters("/budgets", query));
        }

        private string GetHistoryRowClass(BudgetHistoryReportRow row)
        {
            return SelectedSalary?.Id == row.BudgetId
                ? "report-history-current"
                : string.Empty;
        }

        private static string FormatHistoryPeriod(DateTime month)
        {
            return month.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string GetUsageBarWidth(decimal usagePercent)
        {
            var boundedPercent = Math.Min(Math.Max(usagePercent, 0m), 100m);
            return $"{boundedPercent.ToString("0.##", CultureInfo.InvariantCulture)}%";
        }

        private string GetVarianceCaption(decimal variance)
        {
            return variance switch
            {
                > 0m => "over target",
                < 0m => IsSelectedPeriodCurrent ? "remaining" : "under target",
                _ => "on target"
            };
        }

        private string GetStatusSummaryDetail(BudgetSpendStatus status)
        {
            var amount = status switch
            {
                BudgetSpendStatus.Overspending => OverspendingRows.Sum(row => Math.Max(row.Variance, 0m)),
                BudgetSpendStatus.DoingOkay => DoingOkayRows.Sum(row => Math.Abs(Math.Min(row.Variance, 0m))),
                BudgetSpendStatus.TargetNotMet => TargetNotMetRows.Sum(row => Math.Abs(Math.Min(row.Variance, 0m))),
                _ => UnderspendingRows.Sum(row => Math.Abs(Math.Min(row.Variance, 0m)))
            };

            if (IsSelectedPeriodCurrent)
            {
                return status switch
                {
                    BudgetSpendStatus.Overspending => $"{FormatCurrency(amount)} over target",
                    BudgetSpendStatus.DoingOkay => $"{FormatCurrency(amount)} healthy remaining",
                    BudgetSpendStatus.TargetNotMet => $"{FormatCurrency(amount)} short",
                    _ => $"{FormatCurrency(amount)} underused"
                };
            }

            return status switch
            {
                BudgetSpendStatus.Overspending => $"{FormatCurrency(amount)} over target",
                BudgetSpendStatus.DoingOkay => $"{FormatCurrency(amount)} under target",
                BudgetSpendStatus.TargetNotMet => $"{FormatCurrency(amount)} short of target",
                _ => $"{FormatCurrency(amount)} under target"
            };
        }

        private static string GetStatusClass(BudgetSpendStatus status)
        {
            return status switch
            {
                BudgetSpendStatus.Overspending => "report-status-over",
                BudgetSpendStatus.TargetNotMet => "report-status-over",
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
                BudgetSpendStatus.TargetNotMet => "Target not met",
                _ => "Underspending"
            };
        }

        private string GetSelectedPeriodStatusLabel(BudgetSpendStatus status)
        {
            return IsSelectedPeriodCurrent
                ? GetStatusLabel(status)
                : GetPastStatusLabel(status);
        }

        private static string GetPastStatusLabel(BudgetSpendStatus status)
        {
            return status switch
            {
                BudgetSpendStatus.Overspending => "Overspent",
                BudgetSpendStatus.DoingOkay => "Went well",
                BudgetSpendStatus.TargetNotMet => "Target missed",
                _ => "Underspent"
            };
        }

        private static string GetHistoryStatusLabel(BudgetHistoryReportRow row)
        {
            if (IsPeriodCurrent(row.PeriodStartDate, row.PeriodEndDate))
            {
                return GetStatusLabel(row.Status);
            }

            return GetPastStatusLabel(row.Status);
        }

        private static bool IsPeriodCurrent(DateTime periodStartDate, DateTime periodEndDate)
        {
            var today = DateTime.Today;
            return periodStartDate.Date <= today && today <= periodEndDate.Date;
        }

        private string GetRowInsight(BudgetSpendingReportRow row)
        {
            if (!IsSelectedPeriodCurrent)
            {
                return row.Status switch
                {
                    BudgetSpendStatus.Overspending => $"{FormatCurrency(row.Variance)} over target",
                    BudgetSpendStatus.TargetNotMet => $"{FormatCurrency(Math.Abs(row.Variance))} short of target",
                    BudgetSpendStatus.DoingOkay => row.Variance == 0m
                        ? "On target"
                        : $"{FormatCurrency(Math.Abs(row.Variance))} under target",
                    _ => $"{FormatCurrency(Math.Abs(row.Variance))} under target"
                };
            }

            return row.Status switch
            {
                BudgetSpendStatus.Overspending => $"{FormatCurrency(row.Variance)} above target",
                BudgetSpendStatus.TargetNotMet => $"{FormatCurrency(Math.Abs(row.Variance))} short of target",
                BudgetSpendStatus.DoingOkay => row.Variance == 0m
                    ? "Exactly on target"
                    : row.IsMinimumAmount
                        ? $"{FormatCurrency(row.Variance)} above minimum"
                        : $"{FormatCurrency(Math.Abs(row.Variance))} still available",
                _ => $"{FormatCurrency(Math.Abs(row.Variance))} below target"
            };
        }

        private static string GetTargetBasis(BudgetSpendingReportRow row)
        {
            return row.IsMinimumAmount ? "Minimum target" : "Maximum target";
        }

        private static BudgetSpendStatus GetSelectedStatus(BudgetHealthView view)
        {
            return view switch
            {
                BudgetHealthView.Overspending => BudgetSpendStatus.Overspending,
                BudgetHealthView.GoingWell => BudgetSpendStatus.DoingOkay,
                BudgetHealthView.TargetsNotMet => BudgetSpendStatus.TargetNotMet,
                _ => BudgetSpendStatus.Underspending
            };
        }

        private static decimal GetHealthChartAmount(BudgetSpendingReportRow row)
        {
            return row.Status switch
            {
                BudgetSpendStatus.Overspending => Math.Max(row.Variance, 0m),
                BudgetSpendStatus.TargetNotMet => Math.Abs(Math.Min(row.Variance, 0m)),
                BudgetSpendStatus.DoingOkay when row.IsMinimumAmount => Math.Max(row.Variance, 0m),
                _ => Math.Abs(Math.Min(row.Variance, 0m))
            };
        }

        private static string GetVarianceClass(BudgetSpendingReportRow row)
        {
            return row.Status switch
            {
                BudgetSpendStatus.Overspending => "report-variance-over",
                BudgetSpendStatus.TargetNotMet => "report-variance-over",
                BudgetSpendStatus.DoingOkay when row.IsMinimumAmount && row.Variance > 0m => "report-variance-under",
                _ => GetVarianceClass(row.Variance)
            };
        }

        private static string GetSalaryKey(BudgetPeriodInfo salary)
        {
            return GetSalaryKey(salary.Id, salary.Month);
        }

        private static string GetSalaryKey(int salaryId, DateTime month)
        {
            return $"{salaryId}:{month.Year:D4}-{month.Month:D2}";
        }

        private static bool TryParseSalaryKey(
            string? value,
            out int budgetPeriodId,
            out DateTime budgetMonth)
        {
            budgetPeriodId = 0;
            budgetMonth = default;
            var parts = value?.Split(':', 2, StringSplitOptions.TrimEntries);
            return parts is { Length: 2 } &&
                int.TryParse(parts[0], CultureInfo.InvariantCulture, out budgetPeriodId) &&
                DateTime.TryParseExact(
                    parts[1],
                    "yyyy-MM",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out budgetMonth);
        }

        private static string FormatMonth(DateTime month)
        {
            return month.ToString("MMM yyyy", CultureInfo.InvariantCulture);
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

        private enum ReportView
        {
            Snapshot,
            History,
            Analysis
        }

        private enum BudgetHealthView
        {
            Overspending,
            GoingWell,
            TargetsNotMet,
            Underspending
        }

        private enum BudgetHistorySubView
        {
            Table,
            Graph
        }

        private enum AnalysisSubView
        {
            Analysis,
            Details
        }

        private sealed record BudgetStatusSummary(
            string Label,
            int Count,
            string Detail,
            BudgetSpendStatus Status);

    }
}
