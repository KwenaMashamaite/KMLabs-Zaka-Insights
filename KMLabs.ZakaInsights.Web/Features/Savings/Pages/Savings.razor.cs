using System.Globalization;

namespace KMLabs.ZakaInsights.Web.Features.Savings.Pages
{
    public partial class Savings
    {
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        private SavingsView activeView = SavingsView.Current;
        private string? targetName;
        private decimal? targetAmount;
        private decimal? targetSavedAmount;
        private DateTime? targetDate = DateTime.Today.AddMonths(6);

        private readonly List<SavingsAccount> savingsAccounts =
        [
            new("Emergency fund", "Emergency", "Capitec Bank", 42_500m),
            new("Travel fund", "Travel", "Discovery Bank", 18_750m),
            new("Holiday savings", "Holiday", "Capitec Bank", 9_200m)
        ];

        private readonly List<SavingsTarget> savingsTargets =
        [
            new("Emergency buffer", 60_000m, 42_500m, DateTime.Today.AddMonths(8)),
            new("December travel", 35_000m, 18_750m, DateTime.Today.AddMonths(5)),
            new("Home upgrades", 22_000m, 7_400m, DateTime.Today.AddMonths(10))
        ];

        private IReadOnlyList<SavingsAccount> SavingsAccounts => savingsAccounts;

        private IReadOnlyList<SavingsTarget> SavingsTargets => savingsTargets;

        private decimal TotalSavings => SavingsAccounts.Sum(account => account.Balance);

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
            string.IsNullOrWhiteSpace(targetName) ||
            targetAmount is null or <= 0m ||
            targetSavedAmount is null or < 0m ||
            targetDate is null;

        private void SetActiveView(SavingsView view)
        {
            activeView = view;
        }

        private string GetViewButtonClass(SavingsView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private void AddTarget()
        {
            if (IsAddTargetDisabled)
            {
                return;
            }

            savingsTargets.Insert(0, new SavingsTarget(
                targetName!.Trim(),
                targetAmount!.Value,
                Math.Min(targetSavedAmount!.Value, targetAmount.Value),
                targetDate!.Value));

            targetName = null;
            targetAmount = null;
            targetSavedAmount = null;
            targetDate = DateTime.Today.AddMonths(6);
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

        private sealed record SavingsAccount(string Name, string ShortName, string BankName, decimal Balance);

        private sealed record SavingsTarget(string Name, decimal TargetAmount, decimal SavedAmount, DateTime TargetDate)
        {
            public decimal ProgressPercentage => TargetAmount <= 0m ? 0m : Math.Min(100m, SavedAmount / TargetAmount * 100m);
        }
    }
}
