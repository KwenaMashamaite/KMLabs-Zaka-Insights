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
        private const string AllAccountsValue = "";

        private SavingsView activeView = SavingsView.Current;
        private string selectedAccountNumber = AllAccountsValue;
        private string? targetAccountNumber;
        private string? targetName;
        private decimal? targetAmount;
        private DateTime? targetDate = DateTime.Today.AddMonths(6);
        private bool isLoading;
        private string? errorMessage;
        private IReadOnlyList<SavingsAccountInfo> savingsAccounts = [];
        private IReadOnlyList<SavingsTarget> savingsTargets = [];

        private IReadOnlyList<SavingsAccountInfo> VisibleSavingsAccounts => string.IsNullOrWhiteSpace(selectedAccountNumber)
            ? savingsAccounts
            : savingsAccounts
                .Where(account => string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase))
                .ToList();

        private IReadOnlyList<SavingsTarget> VisibleSavingsTargets => string.IsNullOrWhiteSpace(selectedAccountNumber)
            ? savingsTargets
            : savingsTargets
                .Where(target => string.Equals(target.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase))
                .ToList();

        private decimal TotalSavings => VisibleSavingsAccounts.Sum(account => account.CurrentBalance);

        private decimal TotalTargetAmount => VisibleSavingsTargets.Sum(target => target.TargetAmount);

        private decimal TotalTargetSaved => VisibleSavingsTargets.Sum(target => target.SavedAmount);

        private bool HasActiveTarget => savingsTargets.Any(target => GetProgressPercentage(target) < 100m);

        private bool ShouldShowTargetForm =>
            activeView == SavingsView.Targets &&
            !isLoading &&
            string.IsNullOrWhiteSpace(errorMessage);

        private IReadOnlyList<SavingsMetric> SavingsMetrics =>
        [
            new("Total savings", FormatCurrency(TotalSavings)),
            new("Savings accounts", VisibleSavingsAccounts.Count.ToString("N0", CultureInfo.InvariantCulture)),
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
            HasActiveTarget ||
            string.IsNullOrWhiteSpace(targetAccountNumber) ||
            string.IsNullOrWhiteSpace(targetName) ||
            targetAmount is null or <= 0m ||
            targetDate is null;

        protected override async Task OnInitializedAsync()
        {
            await LoadSavingsAsync();
        }

        private void SetActiveView(SavingsView view)
        {
            activeView = view;
        }

        private Task OnSelectedAccountChanged(string value)
        {
            selectedAccountNumber = value ?? AllAccountsValue;
            return Task.CompletedTask;
        }

        private string GetViewButtonClass(SavingsView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private string GetSavingsWorkspaceClass()
        {
            return ShouldShowTargetForm ? "savings-target-page-grid" : string.Empty;
        }

        private async Task AddTarget()
        {
            if (IsAddTargetDisabled)
            {
                return;
            }

            var request = new CreateSavingsTargetRequest(
                targetAccountNumber!.Trim(),
                targetName!.Trim(),
                targetAmount!.Value,
                targetDate!.Value);

            await ZakaInsightsClient.PostAsync<CreateSavingsTargetRequest, SavingsTarget>(
                "api/savings/targets",
                request);

            targetName = null;
            targetAmount = null;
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
                SyncSelectedAccounts();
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

        private void SyncSelectedAccounts()
        {
            var accountNumbers = savingsAccounts
                .Select(account => account.AccountNumber)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(selectedAccountNumber) &&
                !accountNumbers.Contains(selectedAccountNumber))
            {
                selectedAccountNumber = AllAccountsValue;
            }

            if (string.IsNullOrWhiteSpace(targetAccountNumber) ||
                !accountNumbers.Contains(targetAccountNumber))
            {
                targetAccountNumber = savingsAccounts.FirstOrDefault()?.AccountNumber;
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

        private static string GetTargetStatus(SavingsTarget target)
        {
            if (GetProgressPercentage(target) >= 100m)
            {
                return "Met";
            }

            return target.TargetDate.Date < DateTime.Today
                ? "Failed"
                : "In progress";
        }

        private static string GetTargetStatusClass(SavingsTarget target)
        {
            return GetTargetStatus(target) switch
            {
                "Met" => "target-met",
                "Failed" => "target-failed",
                _ => "target-in-progress"
            };
        }

        private static string FormatCurrency(decimal value)
        {
            var amount = Math.Abs(value).ToString("N2", CurrencyCulture);
            return value < 0m ? $"(R{amount})" : $"R{amount}";
        }

        private static string FormatDate(DateTime value)
        {
            return value == default ? "-" : value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private enum SavingsView
        {
            Current,
            Targets
        }

        private sealed record SavingsMetric(string Label, string Value);
    }
}
