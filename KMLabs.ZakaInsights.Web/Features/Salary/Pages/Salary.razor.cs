using System.Globalization;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using KMLabs.ZakaInsights.DTOs.Salary;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Features.Salary.Pages
{
    public partial class Salary
    {
        private const string AllProviders = "All";
        private const string SageProvider = "Sage";
        private const string PaySlipViewerId = "payslip-document-viewer";
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private readonly ApexCharts.ApexChartOptions<SalaryBreakdownItem> salaryCtcBreakdownPieOptions =
            CreateSalaryCtcBreakdownPieOptions();
        private readonly ApexCharts.ApexChartOptions<SalaryHistoryPoint> salaryHistoryChartOptions =
            CreateSalaryHistoryChartOptions();

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IJSRuntime Js { get; set; } = default!;

        private IReadOnlyList<PaySlip> paySlips = [];
        private PaySlip? SelectedPaySlip { get; set; }
        private string selectedProvider = AllProviders;
        private string search = string.Empty;
        private string? statusMessage;
        private string? actionErrorMessage;
        private Severity statusSeverity = Severity.Info;
        private bool isLoading = true;
        private bool isDeleteDialogOpen;
        private bool isDeleting;
        private bool isPaySlipDocumentDialogOpen;
        private bool isLoadingPaySlipDocument;
        private SalaryView activeView = SalaryView.PaySlips;
        private SalaryHistorySubView activeSalaryHistoryView = SalaryHistorySubView.History;
        private SalaryLineItemView activeLineItemView = SalaryLineItemView.CostToCompany;
        private SalaryBreakdownBasis breakdownBasis = SalaryBreakdownBasis.Ctc;
        private SalaryHistoryMetric salaryHistoryMetric = SalaryHistoryMetric.All;
        private SalaryHistoryPeriod salaryHistoryPeriod = SalaryHistoryPeriod.SixMonths;
        private DateTime? salaryHistoryFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        private DateTime? salaryHistoryToDate = DateTime.Today;
        private SalaryHistoryMetric salaryIncreaseMetric = SalaryHistoryMetric.All;
        private SalaryHistoryPeriod salaryIncreasePeriod = SalaryHistoryPeriod.Custom;
        private DateTime? salaryIncreaseFromDate;
        private DateTime? salaryIncreaseToDate;
        private SalaryHistoryMetric salaryAnnualMetric = SalaryHistoryMetric.All;
        private SalaryAnnualPeriod salaryAnnualPeriod = SalaryAnnualPeriod.AllYears;

        private IReadOnlyList<PaySlip> FilteredPaySlips => paySlips
            .Where(MatchesSearch)
            .Where(MatchesProvider)
            .ToList();

        private string Search
        {
            get => search;
            set
            {
                if (string.Equals(search, value, StringComparison.Ordinal))
                    return;

                search = value ?? string.Empty;
                SelectedPaySlip = FilteredPaySlips.FirstOrDefault();
            }
        }

        private IReadOnlyList<PaySlip> ProviderPaySlips => paySlips
            .Where(MatchesProvider)
            .ToList();

        private IReadOnlyList<SalaryHistoryPoint> SalaryHistoryPoints => BuildSalaryHistoryPoints();

        private IReadOnlyList<SalaryIncreaseMetricResult> SalaryIncreaseMetrics => BuildSalaryIncreaseMetrics();

        private IReadOnlyList<SalaryAnnualRow> SalaryAnnualRows => BuildSalaryAnnualRows();

        private bool HasAnnualBonusData => SalaryAnnualRows.Any(row => row.Bonus != 0m);

        private SalaryHistoryMetric EffectiveSalaryAnnualMetric =>
            salaryAnnualMetric == SalaryHistoryMetric.Bonus && !HasAnnualBonusData
                ? SalaryHistoryMetric.All
                : salaryAnnualMetric;

        private IReadOnlyList<SalaryAnnualMetricDefinition> SalaryAnnualMetricColumns =>
        new List<SalaryAnnualMetricDefinition>
        {
            new(SalaryHistoryMetric.Ctc, "CTC")
        }
        .Concat(HasAnnualBonusData
            ? [new SalaryAnnualMetricDefinition(SalaryHistoryMetric.Bonus, "Bonus")]
            : [])
        .Concat(
        [
            new SalaryAnnualMetricDefinition(SalaryHistoryMetric.Gross, "Gross"),
            new SalaryAnnualMetricDefinition(SalaryHistoryMetric.Deductions, "Deductions"),
            new SalaryAnnualMetricDefinition(SalaryHistoryMetric.Nett, "Nett")
        ])
        .Where(metric => EffectiveSalaryAnnualMetric == SalaryHistoryMetric.All || metric.Metric == EffectiveSalaryAnnualMetric)
        .ToList();

        private IReadOnlyList<decimal> SalaryIncreaseChartTicks => Enumerable
            .Range(0, 6)
            .Select(index => SalaryIncreaseChartMaxValue * index / 5m)
            .OrderByDescending(value => value)
            .ToList();

        private decimal SalaryIncreaseChartMaxValue
        {
            get
            {
                var maximumValue = SalaryIncreaseMetrics
                    .SelectMany(metric => new[] { metric.From, metric.To })
                    .DefaultIfEmpty()
                    .Max();
                if (maximumValue <= 0m)
                {
                    return 1m;
                }

                var roughStep = maximumValue / 5m;
                var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)roughStep)));
                var normalizedStep = roughStep / magnitude;
                var step = normalizedStep <= 1m
                    ? 1m
                    : normalizedStep <= 2m
                        ? 2m
                        : normalizedStep <= 2.5m
                            ? 2.5m
                        : normalizedStep <= 5m
                            ? 5m
                            : 10m;
                return step * magnitude * 5m * 1.1m;
            }
        }

        private IReadOnlyList<decimal> SalaryAnnualChartTicks => Enumerable
            .Range(0, 6)
            .Select(index => SalaryAnnualChartMaxValue * index / 5m)
            .OrderByDescending(value => value)
            .ToList();

        private decimal SalaryAnnualChartMaxValue
        {
            get
            {
                var maximumValue = SalaryAnnualRows
                    .SelectMany(row => SalaryAnnualMetricColumns.Select(metric => GetAnnualMetricValue(row, metric.Metric)))
                    .DefaultIfEmpty()
                    .Max();
                if (maximumValue <= 0m)
                {
                    return 1m;
                }

                var roughStep = maximumValue / 5m;
                var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)roughStep)));
                return Math.Ceiling(maximumValue * 1.1m / magnitude) * magnitude;
            }
        }

        private bool IsSalaryHistoryCustomDateRange => salaryHistoryPeriod == SalaryHistoryPeriod.Custom;

        private bool IsSalaryIncreaseCustomDateRange => salaryIncreasePeriod == SalaryHistoryPeriod.Custom;

        private string SalaryIncreaseFromLabel => CurrentSalaryIncreaseComparison is { } comparison
            ? FormatSalaryMonth(comparison.FromMonth)
            : "—";

        private string SalaryIncreaseToLabel => CurrentSalaryIncreaseComparison is { } comparison
            ? FormatSalaryMonth(comparison.ToMonth)
            : "—";

        private string ActiveViewTitle => activeView switch
        {
            SalaryView.History => "Salary history",
            SalaryView.Benefits => "Benefits",
            _ => "Salary"
        };

        private SalaryIncreaseComparison? CurrentSalaryIncreaseComparison => BuildSalaryIncreaseComparison();

        private decimal? SelectedPaySlipBonusAmount
        {
            get
            {
                if (SelectedPaySlip is not { } paySlip)
                {
                    return null;
                }

                var bonusAmount = paySlip.Earnings
                    .Where(IsBonusItem)
                    .Sum(item => item.Amount);

                return bonusAmount == 0m ? null : bonusAmount;
            }
        }

        private string SalaryTotalStripClass => SelectedPaySlipBonusAmount.HasValue
            ? "budget-stats salary-total-strip salary-total-strip-with-bonus"
            : "budget-stats salary-total-strip";

        private IReadOnlyList<PaySlipItem> ActiveLineItems => (SelectedPaySlip, activeLineItemView) switch
        {
            ({ } paySlip, SalaryLineItemView.Earnings) => paySlip.Earnings,
            ({ } paySlip, SalaryLineItemView.Deductions) => paySlip.Deductions,
            ({ } paySlip, _) => paySlip.CostToCompanyItems,
            _ => []
        };

        private IReadOnlyList<SalaryBreakdownItem> CtcBreakdownItems
        {
            get
            {
                if (SelectedPaySlip is not { } paySlip)
                {
                    return [];
                }

                SalaryBreakdownItem[] items = breakdownBasis == SalaryBreakdownBasis.Ctc
                    ? BuildCtcBreakdownItems(paySlip)
                    :
                    [
                        new("Employee deductions", Math.Max(0m, paySlip.TotalDeductions)),
                        new("Nett pay", Math.Max(0m, paySlip.NettPay))
                    ];

                return items.Where(item => item.Amount > 0m).ToList();
            }
        }

        private static SalaryBreakdownItem[] BuildCtcBreakdownItems(PaySlip paySlip)
        {
            var ctcAmount = Math.Max(0m, paySlip.CostToCompany);
            var employerContributions = Math.Min(
                ctcAmount,
                Math.Max(0m, paySlip.CostToCompanyItems.Sum(item => item.Amount)));
            var salaryPackage = ctcAmount - employerContributions;

            return
            [
                new("Employer contributions", employerContributions),
                new("Salary package", salaryPackage)
            ];
        }

        private string BreakdownChartName => breakdownBasis == SalaryBreakdownBasis.Ctc
            ? "CTC breakdown"
            : "Gross breakdown";

        protected override async Task OnInitializedAsync()
        {
            await LoadPaySlipsAsync();
        }

        private async Task LoadPaySlipsAsync()
        {
            isLoading = true;
            statusMessage = null;

            try
            {
                paySlips = await ZakaInsightsClient.GetAsync<IReadOnlyList<PaySlip>>("api/salary/payslips");
                InitializeSalaryIncreaseDateRange();
                SyncSelectedPaySlip();
            }
            catch (Exception ex)
            {
                paySlips = [];
                SelectedPaySlip = null;
                ShowStatus(ex.Message, Severity.Error);
            }
            finally
            {
                isLoading = false;
            }
        }

        private void OnProviderChanged(string value)
        {
            selectedProvider = value;
            SyncSelectedPaySlip();
        }

        private void SyncSelectedPaySlip()
        {
            SelectedPaySlip = FilteredPaySlips.FirstOrDefault(
                    paySlip => paySlip.Id == SelectedPaySlip?.Id) ??
                FilteredPaySlips.FirstOrDefault();
        }

        private void SetActiveView(SalaryView view)
        {
            activeView = view;
        }

        private void SetSalaryHistoryView(SalaryHistorySubView view)
        {
            activeSalaryHistoryView = view;
        }

        private Task OnSalaryHistoryPeriodChanged(SalaryHistoryPeriod value)
        {
            salaryHistoryPeriod = value;
            if (value == SalaryHistoryPeriod.Custom)
            {
                salaryHistoryFromDate ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
                salaryHistoryToDate ??= DateTime.Today;
            }

            return Task.CompletedTask;
        }

        private Task OnSalaryHistoryFromDateChanged(DateTime? value)
        {
            salaryHistoryFromDate = value;
            salaryHistoryPeriod = SalaryHistoryPeriod.Custom;
            return Task.CompletedTask;
        }

        private Task OnSalaryHistoryToDateChanged(DateTime? value)
        {
            salaryHistoryToDate = value;
            salaryHistoryPeriod = SalaryHistoryPeriod.Custom;
            return Task.CompletedTask;
        }

        private void SetSalaryHistoryMetric(SalaryHistoryMetric metric)
        {
            salaryHistoryMetric = metric;
        }

        private Task OnSalaryIncreasePeriodChanged(SalaryHistoryPeriod value)
        {
            salaryIncreasePeriod = value;
            if (value == SalaryHistoryPeriod.Custom)
            {
                InitializeSalaryIncreaseDateRange();
            }

            return Task.CompletedTask;
        }

        private Task OnSalaryIncreaseFromDateChanged(DateTime? value)
        {
            salaryIncreaseFromDate = value;
            salaryIncreasePeriod = SalaryHistoryPeriod.Custom;
            return Task.CompletedTask;
        }

        private Task OnSalaryIncreaseToDateChanged(DateTime? value)
        {
            salaryIncreaseToDate = value;
            salaryIncreasePeriod = SalaryHistoryPeriod.Custom;
            return Task.CompletedTask;
        }

        private void SetSalaryIncreaseMetric(SalaryHistoryMetric metric)
        {
            salaryIncreaseMetric = metric;
        }

        private Task OnSalaryAnnualPeriodChanged(SalaryAnnualPeriod value)
        {
            salaryAnnualPeriod = value;
            return Task.CompletedTask;
        }

        private void SetSalaryAnnualMetric(SalaryHistoryMetric metric)
        {
            salaryAnnualMetric = metric;
        }

        private void SelectPaySlip(PaySlip paySlip)
        {
            SelectedPaySlip = paySlip;
        }

        private void SetLineItemView(SalaryLineItemView view)
        {
            activeLineItemView = view;
        }

        private void SetBreakdownBasis(SalaryBreakdownBasis basis)
        {
            breakdownBasis = basis;
        }

        private void OpenDeleteDialog()
        {
            actionErrorMessage = null;
            isDeleteDialogOpen = true;
        }

        private async Task ViewPaySlipDocumentAsync()
        {
            if (SelectedPaySlip?.DocumentId is not { } documentId)
            {
                return;
            }

            isPaySlipDocumentDialogOpen = true;
            isLoadingPaySlipDocument = true;
            actionErrorMessage = null;

            try
            {
                var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}");
                await Js.InvokeVoidAsync("zakaDocuments.show", PaySlipViewerId, content, "application/pdf");
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingPaySlipDocument = false;
            }
        }

        private async Task DownloadPaySlipDocumentAsync()
        {
            if (SelectedPaySlip?.DocumentId is not { } documentId)
            {
                return;
            }

            try
            {
                var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}?download=true");
                var fileName = $"Payslip_{SelectedPaySlip.SalaryMonth:MMMM_yyyy}.pdf";
                await Js.InvokeVoidAsync("zakaDocuments.download", content, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
        }

        private async Task ClosePaySlipDocumentDialogAsync()
        {
            isPaySlipDocumentDialogOpen = false;
            actionErrorMessage = null;
            try
            {
                await Js.InvokeVoidAsync("zakaDocuments.release", PaySlipViewerId);
            }
            catch (JSDisconnectedException)
            {
            }
        }

        private void CloseDeleteDialog()
        {
            isDeleteDialogOpen = false;
            actionErrorMessage = null;
        }

        private async Task DeletePaySlipAsync()
        {
            if (SelectedPaySlip == null || isDeleting)
            {
                return;
            }

            var deletedPaySlipId = SelectedPaySlip.Id;
            isDeleting = true;
            actionErrorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync($"api/salary/payslips/{deletedPaySlipId}");
                isDeleteDialogOpen = false;
                SelectedPaySlip = null;
                await LoadPaySlipsAsync();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isDeleting = false;
            }
        }

        private bool MatchesSearch(PaySlip paySlip)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return true;
            }

            var value = search.Trim();
            return paySlip.Provider.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                paySlip.SalaryMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture).Contains(value, StringComparison.OrdinalIgnoreCase) ||
                paySlip.CostToCompanyItems.Any(item => MatchesItem(item, value)) ||
                paySlip.Earnings.Any(item => MatchesItem(item, value)) ||
                paySlip.Deductions.Any(item => MatchesItem(item, value));
        }

        private bool MatchesProvider(PaySlip paySlip)
        {
            return selectedProvider == AllProviders ||
                paySlip.Provider.Equals(selectedProvider, StringComparison.OrdinalIgnoreCase);
        }

        private string GetPaySlipClass(PaySlip paySlip)
        {
            return paySlip.Id == SelectedPaySlip?.Id
                ? "salary-list-item selected"
                : "salary-list-item";
        }

        private static bool MatchesItem(PaySlipItem item, string value)
        {
            return item.Name.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                (item.Description?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        private static bool IsBonusItem(PaySlipItem item)
        {
            return item.Amount != 0m &&
                (item.Name.Contains("bonus", StringComparison.OrdinalIgnoreCase) ||
                 (item.Description?.Contains("bonus", StringComparison.OrdinalIgnoreCase) ?? false));
        }

        private void ShowStatus(string message, Severity severity)
        {
            statusMessage = message;
            statusSeverity = severity;
        }

        private static string FormatCurrency(decimal value)
        {
            return string.Format(CurrencyCulture, "R{0:N2}", value);
        }

        private static string FormatSignedCurrency(decimal value)
        {
            return value >= 0m
                ? $"+{FormatCurrency(value)}"
                : $"-{FormatCurrency(Math.Abs(value))}";
        }

        private static string FormatPercentage(decimal value)
        {
            return value >= 0m
                ? $"+{value:0.0}%"
                : $"{value:0.0}%";
        }

        private static string FormatChartAmount(decimal value)
        {
            return value.ToString("#,##0", CurrencyCulture);
        }

        private static string FormatAnnualCurrency(decimal value)
        {
            return string.Format(CurrencyCulture, "R{0:N0}", value);
        }

        private static string FormatSalaryMonth(DateTime value)
        {
            return value.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static ApexCharts.ApexChartOptions<SalaryBreakdownItem> CreateSalaryCtcBreakdownPieOptions()
        {
            var options = ZakaApexChartOptions.CurrencyPie<SalaryBreakdownItem>(useLegend: false);
            options.Tooltip!.Enabled = false;
            options.DataLabels.Formatter = """
                function(percentage) {
                    return Number(percentage || 0).toFixed(1) + '%';
                }
                """;
            options.PlotOptions!.Pie!.DataLabels!.MinAngleToShowLabel = 0;
            options.Legend = new ApexCharts.Legend
            {
                Show = true,
                Position = ApexCharts.LegendPosition.Right,
                Formatter = """
                    function(seriesName, options) {
                        const amount = options.w.globals.series[options.seriesIndex];
                        return seriesName + ' - R' + Number(amount).toLocaleString('en-ZA', {
                            minimumFractionDigits: 2,
                            maximumFractionDigits: 2
                        });
                    }
                    """,
                Labels = new ApexCharts.LegendLabels
                {
                    UseSeriesColors = false
                }
            };
            options.PlotOptions!.Pie!.Donut = new ApexCharts.PlotOptionsDonut
            {
                Size = "65%",
                Labels = new ApexCharts.DonutLabels
                {
                    Show = true,
                    Total = new ApexCharts.DonutLabelTotal
                    {
                        Show = true,
                        ShowAlways = true,
                        Label = string.Empty,
                        Formatter = """
                            function(chart) {
                                const total = chart.globals.seriesTotals.reduce(
                                    (sum, amount) => sum + Number(amount || 0),
                                    0);
                                return 'R' + total.toLocaleString('en-ZA', {
                                    minimumFractionDigits: 2,
                                    maximumFractionDigits: 2
                                });
                            }
                            """
                    }
                }
            };
            return options;
        }

        private static ApexCharts.ApexChartOptions<SalaryHistoryPoint> CreateSalaryHistoryChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<SalaryHistoryPoint>();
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
                    Text = "Salary month"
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

        private IReadOnlyList<SalaryHistoryPoint> BuildSalaryHistoryPoints()
        {
            var periodStart = GetSalaryHistoryPeriodStart();
            var periodEnd = GetSalaryHistoryPeriodEnd();
            var visiblePaySlips = ProviderPaySlips
                .Where(paySlip => !periodStart.HasValue || paySlip.SalaryMonth.Date >= periodStart.Value)
                .Where(paySlip => !periodEnd.HasValue || paySlip.SalaryMonth.Date <= periodEnd.Value)
                .ToList();

            if (visiblePaySlips.Count == 0)
            {
                return [];
            }

            var firstMonth = periodStart is { } start
                ? new DateTime(start.Year, start.Month, 1)
                : new DateTime(
                    visiblePaySlips.Min(paySlip => paySlip.SalaryMonth).Year,
                    visiblePaySlips.Min(paySlip => paySlip.SalaryMonth).Month,
                    1);
            var lastDate = periodEnd ?? visiblePaySlips.Max(paySlip => paySlip.SalaryMonth);
            var lastMonth = new DateTime(lastDate.Year, lastDate.Month, 1);
            var monthlyTotals = visiblePaySlips
                .GroupBy(paySlip => new DateTime(paySlip.SalaryMonth.Year, paySlip.SalaryMonth.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => new SalaryHistoryTotals(
                        group.Sum(paySlip => paySlip.CostToCompany),
                        group.Sum(paySlip => paySlip.GrossPay),
                        group.Sum(paySlip => paySlip.NettPay),
                        group.Sum(paySlip => paySlip.TotalDeductions)));
            var points = new List<SalaryHistoryPoint>();

            for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
            {
                var totals = monthlyTotals.GetValueOrDefault(month) ?? new SalaryHistoryTotals(0m, 0m, 0m, 0m);
                points.Add(new SalaryHistoryPoint(
                    month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    totals.Ctc,
                    totals.Gross,
                    totals.Nett,
                    totals.Deductions));
            }

            return points;
        }

        private IReadOnlyList<SalaryIncreaseMetricResult> BuildSalaryIncreaseMetrics()
        {
            if (CurrentSalaryIncreaseComparison is not { } comparison)
            {
                return [];
            }

            SalaryIncreaseMetricResult[] metrics =
            [
                new(SalaryHistoryMetric.Ctc, "CTC", comparison.FromCtc, comparison.ToCtc),
                new(SalaryHistoryMetric.Gross, "Gross", comparison.FromGross, comparison.ToGross),
                new(SalaryHistoryMetric.Deductions, "Deductions", comparison.FromDeductions, comparison.ToDeductions),
                new(SalaryHistoryMetric.Nett, "Nett", comparison.FromNett, comparison.ToNett)
            ];

            return metrics
                .Where(metric => salaryIncreaseMetric == SalaryHistoryMetric.All || metric.Metric == salaryIncreaseMetric)
                .ToList();
        }

        private IReadOnlyList<SalaryAnnualRow> BuildSalaryAnnualRows()
        {
            return ProviderPaySlips
                .GroupBy(paySlip => paySlip.SalaryMonth.Year)
                .OrderBy(group => group.Key)
                .Select(group => new SalaryAnnualRow(
                    group.Key,
                    group.Sum(paySlip => paySlip.CostToCompany),
                    group.Sum(GetBonusAmount),
                    group.Sum(paySlip => paySlip.GrossPay),
                    group.Sum(paySlip => paySlip.TotalDeductions),
                    group.Sum(paySlip => paySlip.NettPay)))
                .ToList();
        }

        private static decimal GetBonusAmount(PaySlip paySlip)
        {
            return paySlip.Earnings
                .Where(IsBonusItem)
                .Sum(item => item.Amount);
        }

        private static decimal GetAnnualMetricValue(SalaryAnnualRow row, SalaryHistoryMetric metric)
        {
            return metric switch
            {
                SalaryHistoryMetric.Ctc => row.Ctc,
                SalaryHistoryMetric.Bonus => row.Bonus,
                SalaryHistoryMetric.Gross => row.Gross,
                SalaryHistoryMetric.Deductions => row.Deductions,
                SalaryHistoryMetric.Nett => row.Nett,
                _ => 0m
            };
        }

        private SalaryIncreaseComparison? BuildSalaryIncreaseComparison()
        {
            var periodStart = GetSalaryIncreasePeriodStart();
            var periodEnd = GetSalaryIncreasePeriodEnd();
            var visiblePaySlips = ProviderPaySlips
                .Where(paySlip => !periodStart.HasValue || paySlip.SalaryMonth.Date >= periodStart.Value)
                .Where(paySlip => !periodEnd.HasValue || paySlip.SalaryMonth.Date <= periodEnd.Value)
                .GroupBy(paySlip => new DateTime(paySlip.SalaryMonth.Year, paySlip.SalaryMonth.Month, 1))
                .OrderBy(group => group.Key)
                .Select(group => new SalaryIncreasePeriod(
                    group.Key,
                    group.Sum(paySlip => paySlip.CostToCompany),
                    group.Sum(paySlip => paySlip.GrossPay),
                    group.Sum(paySlip => paySlip.TotalDeductions),
                    group.Sum(paySlip => paySlip.NettPay)))
                .ToList();

            return visiblePaySlips.Count < 2
                ? null
                : new SalaryIncreaseComparison(visiblePaySlips[0], visiblePaySlips[^1]);
        }

        private void InitializeSalaryIncreaseDateRange()
        {
            if (salaryIncreaseFromDate.HasValue && salaryIncreaseToDate.HasValue)
            {
                return;
            }

            var providerSalaryMonths = ProviderPaySlips
                .Select(paySlip => paySlip.SalaryMonth)
                .ToList();
            if (providerSalaryMonths.Count == 0)
            {
                salaryIncreaseFromDate ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
                salaryIncreaseToDate ??= DateTime.Today;
                return;
            }

            var firstMonth = providerSalaryMonths.Min();
            var lastMonth = providerSalaryMonths.Max();
            salaryIncreaseFromDate ??= new DateTime(firstMonth.Year, firstMonth.Month, 1);
            salaryIncreaseToDate ??= new DateTime(
                lastMonth.Year,
                lastMonth.Month,
                DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month));
        }

        private DateTime? GetSalaryIncreasePeriodStart()
        {
            var latestSalaryMonth = GetLatestProviderSalaryMonth();
            return salaryIncreasePeriod switch
            {
                SalaryHistoryPeriod.ThreeMonths => latestSalaryMonth.AddMonths(-2),
                SalaryHistoryPeriod.SixMonths => latestSalaryMonth.AddMonths(-5),
                SalaryHistoryPeriod.TwelveMonths => latestSalaryMonth.AddMonths(-11),
                SalaryHistoryPeriod.Custom => salaryIncreaseFromDate?.Date,
                _ => null
            };
        }

        private DateTime? GetSalaryIncreasePeriodEnd()
        {
            return salaryIncreasePeriod == SalaryHistoryPeriod.Custom
                ? salaryIncreaseToDate?.Date
                : GetLatestProviderSalaryMonthEnd();
        }

        private decimal GetIncreaseBarHeight(decimal value)
        {
            if (value <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, value / SalaryIncreaseChartMaxValue * 100m);
        }

        private decimal GetChartTickPosition(decimal value)
        {
            return Math.Min(100m, Math.Max(0m, value / SalaryIncreaseChartMaxValue * 100m));
        }

        private string GetChartTickStyle(decimal value)
        {
            return $"bottom: {GetChartTickPosition(value):0.##}%;";
        }

        private string GetIncreaseBarStyle(decimal value)
        {
            return $"height: {GetIncreaseBarHeight(value):0.##}%;";
        }

        private string GetIncreaseBarsStyle()
        {
            return $"grid-template-columns: repeat({Math.Max(1, SalaryIncreaseMetrics.Count)}, minmax(0, 1fr));";
        }

        private decimal GetAnnualBarHeight(decimal value)
        {
            if (value <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, value / SalaryAnnualChartMaxValue * 100m);
        }

        private string GetAnnualChartTickStyle(decimal value)
        {
            var position = Math.Min(100m, Math.Max(0m, value / SalaryAnnualChartMaxValue * 100m));
            return $"bottom: {position:0.##}%;";
        }

        private string GetAnnualBarStyle(decimal value)
        {
            return $"height: {GetAnnualBarHeight(value):0.##}%;";
        }

        private string GetAnnualBarsStyle()
        {
            return $"grid-template-columns: repeat({Math.Max(1, SalaryAnnualRows.Count)}, minmax(0, 1fr));";
        }

        private string GetAnnualMetricBarsStyle()
        {
            return $"grid-template-columns: repeat({Math.Max(1, SalaryAnnualMetricColumns.Count)}, minmax(0, 1fr));";
        }

        private string GetAnnualDetailsGridStyle()
        {
            return $"grid-template-columns: minmax(0, .8fr) repeat({Math.Max(1, SalaryAnnualMetricColumns.Count)}, minmax(0, 1fr));";
        }

        private DateTime? GetSalaryHistoryPeriodStart()
        {
            var latestSalaryMonth = GetLatestProviderSalaryMonth();
            return salaryHistoryPeriod switch
            {
                SalaryHistoryPeriod.ThreeMonths => latestSalaryMonth.AddMonths(-2),
                SalaryHistoryPeriod.SixMonths => latestSalaryMonth.AddMonths(-5),
                SalaryHistoryPeriod.TwelveMonths => latestSalaryMonth.AddMonths(-11),
                SalaryHistoryPeriod.Custom => salaryHistoryFromDate?.Date,
                _ => null
            };
        }

        private DateTime? GetSalaryHistoryPeriodEnd()
        {
            return salaryHistoryPeriod == SalaryHistoryPeriod.Custom
                ? salaryHistoryToDate?.Date
                : GetLatestProviderSalaryMonthEnd();
        }

        private DateTime GetLatestProviderSalaryMonth()
        {
            var latestSalaryDate = ProviderPaySlips
                .Select(paySlip => paySlip.SalaryMonth)
                .DefaultIfEmpty(DateTime.Today)
                .Max();

            return new DateTime(latestSalaryDate.Year, latestSalaryDate.Month, 1);
        }

        private DateTime GetLatestProviderSalaryMonthEnd()
        {
            return GetLatestProviderSalaryMonth()
                .AddMonths(1)
                .AddDays(-1);
        }

        private string GetSalaryHistoryChartKey()
        {
            return $"{selectedProvider}:{salaryHistoryPeriod}:{salaryHistoryMetric}:{salaryHistoryFromDate:O}:{salaryHistoryToDate:O}";
        }

        private string GetSalaryBreakdownChartKey()
        {
            return $"{SelectedPaySlip?.Id}:{breakdownBasis}";
        }

        private string GetViewButtonClass(SalaryView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private string GetSalaryHistoryViewButtonClass(SalaryHistorySubView view)
        {
            return activeSalaryHistoryView == view ? "active-view-button" : string.Empty;
        }

        private string GetSalaryHistoryMetricButtonClass(SalaryHistoryMetric metric)
        {
            return salaryHistoryMetric == metric ? "active-view-button" : string.Empty;
        }

        private string GetSalaryIncreaseMetricButtonClass(SalaryHistoryMetric metric)
        {
            return salaryIncreaseMetric == metric ? "active-view-button" : string.Empty;
        }

        private string GetSalaryAnnualMetricButtonClass(SalaryHistoryMetric metric)
        {
            return salaryAnnualMetric == metric ? "active-view-button" : string.Empty;
        }

        private static string GetSalaryIncreaseMetricClass(SalaryHistoryMetric metric)
        {
            return metric switch
            {
                SalaryHistoryMetric.Ctc => "ctc",
                SalaryHistoryMetric.Bonus => "bonus",
                SalaryHistoryMetric.Gross => "gross",
                SalaryHistoryMetric.Deductions => "deductions",
                SalaryHistoryMetric.Nett => "nett",
                _ => string.Empty
            };
        }

        private string GetLineItemViewButtonClass(SalaryLineItemView view)
        {
            return activeLineItemView == view ? "active-view-button" : string.Empty;
        }

        private enum SalaryView
        {
            PaySlips,
            History,
            Benefits
        }

        private enum SalaryHistorySubView
        {
            History,
            Increase,
            Annual
        }

        private enum SalaryAnnualPeriod
        {
            AllYears
        }

        private enum SalaryHistoryMetric
        {
            All,
            Ctc,
            Bonus,
            Gross,
            Nett,
            Deductions
        }

        private enum SalaryHistoryPeriod
        {
            ThreeMonths,
            SixMonths,
            TwelveMonths,
            AllTime,
            Custom
        }

        private enum SalaryLineItemView
        {
            CostToCompany,
            Earnings,
            Deductions,
            Breakdown
        }

        private enum SalaryBreakdownBasis
        {
            Ctc,
            Gross
        }

        private sealed record SalaryBreakdownItem(string Name, decimal Amount);

        private sealed record SalaryHistoryPoint(
            string Period,
            decimal Ctc,
            decimal Gross,
            decimal Nett,
            decimal Deductions);

        private sealed record SalaryHistoryTotals(
            decimal Ctc,
            decimal Gross,
            decimal Nett,
            decimal Deductions);

        private sealed record SalaryIncreasePeriod(
            DateTime Month,
            decimal Ctc,
            decimal Gross,
            decimal Deductions,
            decimal Nett);

        private sealed record SalaryIncreaseComparison(
            SalaryIncreasePeriod From,
            SalaryIncreasePeriod To)
        {
            public DateTime FromMonth => From.Month;

            public DateTime ToMonth => To.Month;

            public decimal FromCtc => From.Ctc;

            public decimal ToCtc => To.Ctc;

            public decimal FromGross => From.Gross;

            public decimal ToGross => To.Gross;

            public decimal FromDeductions => From.Deductions;

            public decimal ToDeductions => To.Deductions;

            public decimal FromNett => From.Nett;

            public decimal ToNett => To.Nett;
        }

        private sealed record SalaryIncreaseMetricResult(
            SalaryHistoryMetric Metric,
            string Name,
            decimal From,
            decimal To)
        {
            public decimal Increase => To - From;

            public decimal Percentage => From == 0m
                ? 0m
                : Increase / From * 100m;
        }

        private sealed record SalaryAnnualRow(
            int Year,
            decimal Ctc,
            decimal Bonus,
            decimal Gross,
            decimal Deductions,
            decimal Nett);

        private sealed record SalaryAnnualMetricDefinition(
            SalaryHistoryMetric Metric,
            string Name);
    }
}
