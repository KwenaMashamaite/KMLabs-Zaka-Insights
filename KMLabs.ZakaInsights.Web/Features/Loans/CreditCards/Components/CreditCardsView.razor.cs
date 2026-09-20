using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Loans.CreditCards.Components
{
    /// <summary>
    /// Loads and displays the Credit Cards loan category.
    /// </summary>
    public partial class CreditCardsView
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private ZInCreditCardOverview? overview;
        private bool isLoading;
        private string? errorMessage;

        private string HealthLabel => overview?.OverallUtilizationPercent switch
        {
            < 30m => "Healthy",
            <= 50m => "Watch",
            _ => "High"
        };

        private string HealthGuidance => overview?.OverallUtilizationPercent switch
        {
            < 30m => "You are below the recommended 30% utilization.",
            <= 50m => "Your utilization is above 30%. Reducing the balance can improve your credit health.",
            _ => "Your utilization is above 50%. Prioritise reducing your credit-card balances."
        };

        /// <inheritdoc />
        protected override async Task OnInitializedAsync()
        {
            isLoading = true;

            try
            {
                overview = await ZakaInsightsClient.GetAsync<ZInCreditCardOverview>("api/loans/credit-cards");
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

        private static string FormatMoney(decimal value) => $"R{value:N2}";
        private static string FormatPercent(decimal value) => $"{value:N1}%";
        private static string FormatDate(DateTime value) => value.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
        private static string GetProgressWidth(decimal value) => $"{Math.Clamp(value, 0m, 100m).ToString("0.####", CultureInfo.InvariantCulture)}%";

        private static string GetUtilizationClass(decimal value)
        {
            return value switch
            {
                < 30m => "utilization-healthy",
                <= 50m => "utilization-watch",
                _ => "utilization-high"
            };
        }
    }
}
