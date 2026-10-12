using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Loans.Overview.Components
{
    /// <summary>
    /// Loads and displays the customer's debt overview across implemented loan categories.
    /// </summary>
    public partial class LoanOverviewView
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private ZInLoanOverview? overview;
        private ApexCharts.ApexChartOptions<ZInLoanCategoryBreakdown> chartOptions =
            CreateChartOptions([]);
        private bool isLoading;
        private string? errorMessage;

        private string ChartKey => $"loan-overview:{overview?.TotalDebt}:{overview?.Categories.Count}";

        /// <inheritdoc />
        protected override async Task OnInitializedAsync()
        {
            isLoading = true;

            try
            {
                overview = await ZakaInsightsClient.GetAsync<ZInLoanOverview>("api/loans");
                chartOptions = CreateChartOptions(overview?.Categories ?? []);
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
            }
        }

        private static ApexCharts.ApexChartOptions<ZInLoanCategoryBreakdown> CreateChartOptions(
            IReadOnlyList<ZInLoanCategoryBreakdown> categories)
        {
            var options = ZakaApexChartOptions.CurrencyPie<ZInLoanCategoryBreakdown>(useLegend: false);
            options.Colors = categories
                .Select(category => GetCategoryColor(category.Category))
                .ToList();
            options.DataLabels = new ApexCharts.DataLabels
            {
                Enabled = false
            };

            return options;
        }

        private static string GetCategoryColor(string category)
        {
            return category switch
            {
                "credit-cards" => "#ef6464",
                "car-finance" => "#e7a93b",
                _ => "#75c894"
            };
        }

        private static string FormatMoney(decimal value) => $"R{value:N2}";
        private static string FormatPercent(decimal value) => $"{value:N1}%";
    }
}
