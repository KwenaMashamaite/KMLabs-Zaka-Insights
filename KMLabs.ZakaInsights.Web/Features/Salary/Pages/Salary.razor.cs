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
        private SalaryLineItemView activeLineItemView = SalaryLineItemView.CostToCompany;
        private SalaryBreakdownBasis breakdownBasis = SalaryBreakdownBasis.Ctc;

        private IReadOnlyList<PaySlip> FilteredPaySlips => paySlips
            .Where(MatchesSearch)
            .Where(MatchesProvider)
            .ToList();

        private string PaySlipCountLabel => paySlips.Count == 1
            ? "1 payslip imported"
            : $"{paySlips.Count:N0} payslips imported";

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

                var employeeDeductions = Math.Max(0m, paySlip.TotalDeductions);
                var nettPay = Math.Max(0m, paySlip.NettPay);
                SalaryBreakdownItem[] items = breakdownBasis == SalaryBreakdownBasis.Ctc
                    ?
                    [
                        new("Employer contributions", Math.Max(0m, paySlip.CostToCompanyItems.Sum(item => item.Amount))),
                        new("Employee deductions", employeeDeductions),
                        new("Nett pay", nettPay)
                    ]
                    :
                    [
                        new("Employee deductions", employeeDeductions),
                        new("Nett pay", nettPay)
                    ];

                return items.Where(item => item.Amount > 0m).ToList();
            }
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
                SelectedPaySlip = SelectedPaySlip == null
                    ? FilteredPaySlips.FirstOrDefault()
                    : FilteredPaySlips.FirstOrDefault(item => item.Id == SelectedPaySlip.Id) ?? FilteredPaySlips.FirstOrDefault();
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
            SelectedPaySlip = FilteredPaySlips.FirstOrDefault(item => item.Id == SelectedPaySlip?.Id) ??
                FilteredPaySlips.FirstOrDefault();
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

        private void ShowStatus(string message, Severity severity)
        {
            statusMessage = message;
            statusSeverity = severity;
        }

        private static string FormatCurrency(decimal value)
        {
            return string.Format(CurrencyCulture, "R{0:N2}", value);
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

        private string GetLineItemViewButtonClass(SalaryLineItemView view)
        {
            return activeLineItemView == view ? "active-view-button" : string.Empty;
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
    }
}
