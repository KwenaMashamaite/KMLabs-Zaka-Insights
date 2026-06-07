using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Savings.Pages
{
    public partial class Savings
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        private SavingsView activeView = SavingsView.Current;
        private string? targetName;
        private decimal? targetAmount;
        private decimal? targetSavedAmount;
        private DateTime? targetDate = DateTime.Today.AddMonths(6);
        private bool isLoading;
        private string? errorMessage;
        private IReadOnlyList<SavingsAccountInfo> savingsAccounts = [];
        private IReadOnlyList<SavingsTarget> savingsTargets = [];

        private IReadOnlyList<SavingsAccountInfo> SavingsAccounts => savingsAccounts;

        private IReadOnlyList<SavingsTarget> SavingsTargets => savingsTargets;

        private decimal TotalSavings => SavingsAccounts.Sum(account => account.CurrentBalance);

        private decimal TotalTargetAmount => SavingsTargets.Sum(target => target.TargetAmount);

        private decimal TotalTargetSaved => SavingsTargets.Sum(target => target.SavedAmount);

        private IReadOnlyList<SavingsMetric> SavingsMetrics =>
        [
            new("Total savings", FormatCurrency(TotalSavings)),
            new("Savings accounts", SavingsAccounts.Count.ToString("N0", CultureInfo.InvariantCulture)),
            new("Target progress", $"{GetOverallTargetProgress():0}%"),
            new("Still needed", FormatCurrency(Math.Max(0m, TotalTargetAmount - TotalTargetSaved)))
        ];

        private string ActiveViewTitle => activeView switch
        {
            SavingsView.Targets => "Savings targets",
            _ => "Current savings"
        };

        private bool IsAddTargetDisabled =>
            isLoading ||
            string.IsNullOrWhiteSpace(targetName) ||
            targetAmount is null or <= 0m ||
            targetSavedAmount is null or < 0m ||
            targetDate is null;

        protected override async Task OnInitializedAsync()
        {
            await LoadSavingsAsync();
        }

        private void SetActiveView(SavingsView view)
        {
            activeView = view;
        }

        private string GetViewButtonClass(SavingsView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private async Task AddTarget()
        {
            if (IsAddTargetDisabled)
            {
                return;
            }

            var request = new CreateSavingsTargetRequest(
                targetName!.Trim(),
                targetAmount!.Value,
                Math.Min(targetSavedAmount!.Value, targetAmount.Value),
                targetDate!.Value);

            await ZakaInsightsClient.PostAsync<CreateSavingsTargetRequest, SavingsTarget>(
                "api/savings/targets",
                request);

            targetName = null;
            targetAmount = null;
            targetSavedAmount = null;
            targetDate = DateTime.Today.AddMonths(6);

            await LoadSavingsAsync();
        }

        private async Task LoadSavingsAsync()
        {
            isLoading = true;
            errorMessage = null;

            try
            {
                savingsAccounts = await ZakaInsightsClient.GetAsync<IReadOnlyList<SavingsAccountInfo>>("api/savings/accounts");
                savingsTargets = await ZakaInsightsClient.GetAsync<IReadOnlyList<SavingsTarget>>("api/savings/targets");
            }
            catch (Exception ex)
            {
                savingsAccounts = [];
                savingsTargets = [];
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
            }
        }

        private decimal GetOverallTargetProgress()
        {
            return TotalTargetAmount <= 0m ? 0m : Math.Min(100m, TotalTargetSaved / TotalTargetAmount * 100m);
        }

        private string FormatSavingsShare(decimal amount)
        {
            var percentage = TotalSavings <= 0m ? 0m : Math.Round(amount / TotalSavings * 100m, 2);
            return percentage.ToString(CultureInfo.InvariantCulture);
        }

        private static decimal GetProgressPercentage(SavingsTarget target)
        {
            return target.TargetAmount <= 0m ? 0m : Math.Min(100m, target.SavedAmount / target.TargetAmount * 100m);
        }

        private static string FormatCurrency(decimal value)
        {
            var amount = Math.Abs(value).ToString("N2", CurrencyCulture);
            return value < 0m ? $"(R{amount})" : $"R{amount}";
        }

        private enum SavingsView
        {
            Current,
            Targets
        }

        private sealed record SavingsMetric(string Label, string Value);
    }
}
