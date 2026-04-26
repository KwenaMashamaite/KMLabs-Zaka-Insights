using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using System.Globalization;

namespace KMLabs.ZakaInsights.Web.Features.Insights.Pages
{
    public partial class Insights
    {
        [Inject]
        private ICapitecBankService CapitecBankService { get; set; } = default!;

        [Inject]
        private IDiscoveryBankService DiscoveryBankService { get; set; } = default!;

        private InsightProvider selectedProvider = InsightProvider.Capitec;
        private string? accountNumber;
        private string? accountType;
        private DateTime? fromDate;
        private DateTime? toDate;
        private string? classification;
        private string? description;
        private decimal? minimumMoneyIn;
        private decimal? maximumMoneyIn;
        private decimal? minimumMoneyOut;
        private decimal? maximumMoneyOut;
        private decimal? minimumFee;
        private decimal? maximumFee;
        private decimal? minimumBalance;
        private decimal? maximumBalance;
        private string? transactionType;
        private string? details;
        private string? cardNumberMasked;
        private bool? isCredit;
        private decimal? minimumAmount;
        private decimal? maximumAmount;
        private string sortBy = nameof(CapitecBankTransactionSortBy.Date);
        private TransactionSortDirection sortDirection = TransactionSortDirection.Descending;
        private string? selectedSummaryName;
        private string? errorMessage;
        private bool isLoading;
        private bool hasLoadedAccounts;
        private bool filtersExpanded;
        private bool sortExpanded;
        private InsightMode insightMode = InsightMode.BuiltIn;
        private InsightView activeView = InsightView.Overview;
        private InsightGraphType selectedGraphType = InsightGraphType.Cashflow;
        private string? agentInstruction;

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        private IReadOnlyList<BankAccountInfo> accountOptions = Array.Empty<BankAccountInfo>();
        private IReadOnlyList<TransactionSummary> summaries = Array.Empty<TransactionSummary>();
        private IReadOnlyList<InsightTransactionRow> transactions = Array.Empty<InsightTransactionRow>();

        private IReadOnlyList<InsightMetric> Metrics =>
            new[]
            {
                new InsightMetric("Money in", FormatCurrency(GetSummaryTotal("Money in"))),
                new InsightMetric("Money out", FormatCurrency(GetSummaryTotal("Money out"))),
                new InsightMetric("Net movement", FormatCurrency(GetSummaryTotal("Net movement"))),
                new InsightMetric("Transactions", transactions.Count.ToString("N0"))
            };

        private IEnumerable<SortOption> SortOptions => selectedProvider == InsightProvider.Capitec
            ? CapitecSortOptions
            : DiscoverySortOptions;

        private TransactionSummary? SelectedSummary =>
            summaries.FirstOrDefault(summary => summary.Name == selectedSummaryName) ?? summaries.FirstOrDefault();

        private string SelectedSummaryName => SelectedSummary?.Name ?? "Summary";

        private string FilterButtonText => filtersExpanded ? "Hide filters" : "Show filters";

        private string SortButtonText => sortExpanded ? "Hide sort" : "Show sort";

        private string ActiveViewTitle => activeView switch
        {
            _ when insightMode == InsightMode.Agent => "Agent insights",
            InsightView.Transactions => $"{transactions.Count:N0} transactions",
            InsightView.PieChart => SelectedSummaryName,
            _ => "Built-in insights"
        };

        private IReadOnlyList<TransactionSummaryItem> TopSummaryItems =>
            SelectedSummary?.Items.OrderByDescending(item => item.Amount).ToList() ?? [];

        private IReadOnlyList<string> ClassificationOptions =>
            summaries
                .SelectMany(summary => summary.Items.Select(item => item.Name))
                .Concat(transactions.Select(transaction => transaction.Category))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name)
                .ToList();

        private decimal TransactionMoneyInTotal => transactions.Sum(transaction => transaction.MoneyIn ?? 0m);

        private decimal TransactionMoneyOutTotal => transactions.Sum(transaction => transaction.MoneyOut ?? 0m);

        private decimal TransactionFeeTotal => transactions.Sum(transaction => transaction.Fee ?? 0m);

        private IReadOnlyList<CashflowPoint> CashflowPoints => BuildCashflowPoints();

        private IReadOnlyList<ChartAxisLabel> CashflowAxisLabels => BuildCashflowAxisLabels();

        private IReadOnlyList<ChartAxisLabel> NetMovementAxisLabels => BuildNetMovementAxisLabels();

        private IReadOnlyList<ChartAxisLabel> BalanceAxisLabels => BuildBalanceAxisLabels();

        private IReadOnlyList<BalancePoint> BalancePoints => BuildBalancePoints();

        private IReadOnlyList<TransactionSummaryItem> CategoryGraphItems =>
            selectedGraphType switch
            {
                InsightGraphType.MoneyInCategories => GetSummaryItems("Money in"),
                InsightGraphType.FeeCategories => GetSummaryItems("Fees"),
                _ => GetSummaryItems("Money out")
            };

        private bool IsCategoryGraph =>
            selectedGraphType is InsightGraphType.MoneyOutCategories or
                InsightGraphType.MoneyInCategories or
                InsightGraphType.FeeCategories;

        private string SelectedGraphTitle => selectedGraphType switch
        {
            InsightGraphType.MoneyOutCategories => "Money out by category",
            InsightGraphType.MoneyInCategories => "Money in by category",
            InsightGraphType.FeeCategories => "Fees by category",
            InsightGraphType.NetMovement => "Net movement over time",
            InsightGraphType.BalanceTrend => "Balance trend",
            _ => "Cashflow over time"
        };

        private IReadOnlyList<PieChartItem> PieChartItems => BuildPieChartItems();

        private string PieChartGradient => BuildPieChartGradient();

        private int TransactionColumnCount => selectedProvider == InsightProvider.Capitec ? 7 : 5;

        private RenderFragment TransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "110px");
            AddColumn(builder, 1, selectedProvider == InsightProvider.Capitec ? "43%" : "50%");
            AddColumn(builder, 2, "18%");
            AddColumn(builder, 3, "140px");
            AddColumn(builder, 4, "140px");

            if (selectedProvider == InsightProvider.Capitec)
            {
                AddColumn(builder, 5, "120px");
                AddColumn(builder, 6, "150px");
            }
        };

        private static readonly IReadOnlyList<SortOption> CapitecSortOptions =
        [
            new(nameof(CapitecBankTransactionSortBy.Date), "Date"),
            new(nameof(CapitecBankTransactionSortBy.Description), "Description"),
            new(nameof(CapitecBankTransactionSortBy.Classification), "Classification"),
            new(nameof(CapitecBankTransactionSortBy.MoneyIn), "Money in"),
            new(nameof(CapitecBankTransactionSortBy.MoneyOut), "Money out"),
            new(nameof(CapitecBankTransactionSortBy.Fee), "Fee"),
            new(nameof(CapitecBankTransactionSortBy.Balance), "Balance")
        ];

        private static readonly IReadOnlyList<SortOption> DiscoverySortOptions =
        [
            new(nameof(DiscoveryBankTransactionSortBy.Date), "Date"),
            new(nameof(DiscoveryBankTransactionSortBy.Type), "Type"),
            new(nameof(DiscoveryBankTransactionSortBy.Details), "Details"),
            new(nameof(DiscoveryBankTransactionSortBy.Amount), "Amount"),
            new(nameof(DiscoveryBankTransactionSortBy.IsCredit), "Flow")
        ];

        protected override async Task OnInitializedAsync()
        {
            await LoadAccountsAsync();
            await LoadInsightsAsync();
        }

        private async Task OnProviderChanged(InsightProvider provider)
        {
            selectedProvider = provider;
            accountNumber = null;
            accountType = null;
            hasLoadedAccounts = false;
            sortBy = provider == InsightProvider.Capitec
                ? nameof(CapitecBankTransactionSortBy.Date)
                : nameof(DiscoveryBankTransactionSortBy.Date);
            selectedGraphType = InsightGraphType.Cashflow;
            classification = null;
            description = null;
            minimumMoneyIn = null;
            maximumMoneyIn = null;
            minimumMoneyOut = null;
            maximumMoneyOut = null;
            minimumFee = null;
            maximumFee = null;
            minimumBalance = null;
            maximumBalance = null;
            transactionType = null;
            details = null;
            cardNumberMasked = null;
            isCredit = null;
            minimumAmount = null;
            maximumAmount = null;

            await LoadAccountsAsync();
            await LoadInsightsAsync();
        }

        private async Task OnAccountChanged(string selectedAccountNumber)
        {
            SetSelectedAccount(selectedAccountNumber);
            await LoadInsightsAsync();
        }

        private Task OnFromDateChanged(DateTime? value)
        {
            fromDate = value;
            return Task.CompletedTask;
        }

        private Task OnToDateChanged(DateTime? value)
        {
            toDate = value;
            return Task.CompletedTask;
        }

        private Task OnClassificationChanged(string value)
        {
            classification = Clean(value);
            return Task.CompletedTask;
        }

        private void ToggleFilters()
        {
            filtersExpanded = !filtersExpanded;
        }

        private void ToggleSort()
        {
            sortExpanded = !sortExpanded;
        }

        private void SetActiveView(InsightView view)
        {
            activeView = view;
        }

        private Task OnInsightModeChanged(InsightMode mode)
        {
            insightMode = mode;
            return Task.CompletedTask;
        }

        private Task OnGraphTypeChanged(InsightGraphType graphType)
        {
            selectedGraphType = graphType;
            return Task.CompletedTask;
        }

        private async Task OnSortByChanged(string value)
        {
            sortBy = value;
            await LoadInsightsAsync();
        }

        private async Task OnSortDirectionChanged(TransactionSortDirection value)
        {
            sortDirection = value;
            await LoadInsightsAsync();
        }

        private async Task LoadInsightsAsync()
        {
            isLoading = true;
            errorMessage = null;

            try
            {
                if (!hasLoadedAccounts)
                {
                    await LoadAccountsAsync();
                }

                if (!accountOptions.Any() || string.IsNullOrWhiteSpace(accountNumber))
                {
                    summaries = Array.Empty<TransactionSummary>();
                    transactions = Array.Empty<InsightTransactionRow>();
                    selectedSummaryName = null;
                    return;
                }

                if (selectedProvider == InsightProvider.Capitec)
                {
                    await LoadCapitecInsightsAsync();
                }
                else
                {
                    await LoadDiscoveryInsightsAsync();
                }

                selectedSummaryName = summaries.FirstOrDefault()?.Name;
            }
            catch (Exception ex)
            {
                summaries = Array.Empty<TransactionSummary>();
                transactions = Array.Empty<InsightTransactionRow>();
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
            }
        }

        private async Task LoadCapitecInsightsAsync()
        {
            var filter = new CapitecBankTransactionFilter
            {
                AccountNumber = Clean(accountNumber),
                AccountType = GetCapitecAccountTypeFilter(),
                FromDate = fromDate,
                ToDate = toDate,
                Classification = Clean(classification),
                Description = Clean(description),
                MinimumMoneyIn = minimumMoneyIn,
                MaximumMoneyIn = maximumMoneyIn,
                MinimumMoneyOut = minimumMoneyOut,
                MaximumMoneyOut = maximumMoneyOut,
                MinimumFee = minimumFee,
                MaximumFee = maximumFee,
                MinimumBalance = minimumBalance,
                MaximumBalance = maximumBalance,
                Sort = new CapitecBankTransactionSort
                {
                    SortBy = ParseCapitecSort(),
                    Direction = sortDirection
                }
            };

            var transactionResults = await CapitecBankService.GetTransactionsAsync(filter);
            var summaryResults = await CapitecBankService.GetTransactionSummariesAsync(filter);

            transactions = transactionResults
                .Select(transaction => new InsightTransactionRow(
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification,
                    transaction.MoneyIn,
                    transaction.MoneyOut.HasValue ? -transaction.MoneyOut.Value : null,
                    transaction.Fee.HasValue ? -transaction.Fee.Value : null,
                    transaction.Balance))
                .ToList();

            summaries = summaryResults;
        }

        private async Task LoadAccountsAsync()
        {
            accountOptions = selectedProvider == InsightProvider.Capitec
                ? await CapitecBankService.GetAccountsAsync()
                : await DiscoveryBankService.GetAccountsAsync();

            hasLoadedAccounts = true;

            if (accountOptions.Count == 0)
            {
                accountNumber = null;
                accountType = null;
                return;
            }

            if (string.IsNullOrWhiteSpace(accountNumber) ||
                accountOptions.All(account => account.AccountNumber != accountNumber))
            {
                SetSelectedAccount(GetDefaultAccount().AccountNumber);
                return;
            }

            SetSelectedAccount(accountNumber);
        }

        private async Task LoadDiscoveryInsightsAsync()
        {
            var filter = new DiscoveryBankTransactionFilter
            {
                AccountNumber = Clean(accountNumber),
                AccountType = Clean(accountType),
                FromDate = fromDate,
                ToDate = toDate,
                Type = Clean(transactionType),
                Details = Clean(details),
                CardNumberMasked = Clean(cardNumberMasked),
                IsCredit = isCredit,
                MinimumAmount = minimumAmount,
                MaximumAmount = maximumAmount,
                Sort = new DiscoveryBankTransactionSort
                {
                    SortBy = ParseDiscoverySort(),
                    Direction = sortDirection
                }
            };

            var transactionResults = await DiscoveryBankService.GetTransactionsAsync(filter);
            var summaryResults = await DiscoveryBankService.GetTransactionSummariesAsync(filter);

            transactions = transactionResults
                .Select(transaction => new InsightTransactionRow(
                    transaction.Date,
                    transaction.Details,
                    transaction.Type,
                    transaction.IsCredit ? transaction.Amount : null,
                    transaction.IsCredit ? null : transaction.Amount,
                    null,
                    null))
                .ToList();

            summaries = summaryResults;
        }

        private async Task ClearFiltersAsync()
        {
            var currentAccountNumber = accountNumber;
            fromDate = null;
            toDate = null;
            classification = null;
            description = null;
            minimumMoneyIn = null;
            maximumMoneyIn = null;
            minimumMoneyOut = null;
            maximumMoneyOut = null;
            minimumFee = null;
            maximumFee = null;
            minimumBalance = null;
            maximumBalance = null;
            transactionType = null;
            details = null;
            cardNumberMasked = null;
            isCredit = null;
            minimumAmount = null;
            maximumAmount = null;
            sortDirection = TransactionSortDirection.Descending;
            sortBy = selectedProvider == InsightProvider.Capitec
                ? nameof(CapitecBankTransactionSortBy.Date)
                : nameof(DiscoveryBankTransactionSortBy.Date);

            if (!string.IsNullOrWhiteSpace(currentAccountNumber))
            {
                SetSelectedAccount(currentAccountNumber);
            }
            else if (accountOptions.Any())
            {
                SetSelectedAccount(GetDefaultAccount().AccountNumber);
            }

            await LoadInsightsAsync();
        }

        private void SetSelectedAccount(string? selectedAccountNumber)
        {
            accountNumber = selectedAccountNumber;

            var account = accountOptions.FirstOrDefault(item => item.AccountNumber == selectedAccountNumber);
            accountType = account?.AccountType;
        }

        private BankAccountInfo GetDefaultAccount()
        {
            if (selectedProvider == InsightProvider.Capitec)
            {
                return accountOptions.FirstOrDefault(account => IsCapitecTransactionAccount(account.AccountType))
                    ?? accountOptions[0];
            }

            return accountOptions[0];
        }

        private string? GetCapitecAccountTypeFilter()
        {
            return IsCapitecTransactionAccount(accountType) ? "transa" : Clean(accountType);
        }

        private CapitecBankTransactionSortBy ParseCapitecSort()
        {
            return Enum.TryParse<CapitecBankTransactionSortBy>(sortBy, out var parsed)
                ? parsed
                : CapitecBankTransactionSortBy.Date;
        }

        private DiscoveryBankTransactionSortBy ParseDiscoverySort()
        {
            return Enum.TryParse<DiscoveryBankTransactionSortBy>(sortBy, out var parsed)
                ? parsed
                : DiscoveryBankTransactionSortBy.Date;
        }

        private decimal GetSummaryTotal(string name)
        {
            return summaries.FirstOrDefault(summary => summary.Name == name)?.Total ?? 0m;
        }

        private string FormatSummaryBarWidth(decimal amount)
        {
            var max = SelectedSummary?.Items.Select(item => item.Amount).DefaultIfEmpty(0m).Max() ?? 0m;
            var width = max <= 0m ? 0m : Math.Round(amount / max * 100m, 2);
            return width.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private string FormatCategoryBarWidth(decimal amount)
        {
            var max = CategoryGraphItems.Select(item => item.Amount).DefaultIfEmpty(0m).Max();
            var width = max <= 0m ? 0m : Math.Round(amount / max * 100m, 2);
            return width.ToString(CultureInfo.InvariantCulture);
        }

        private IReadOnlyList<TransactionSummaryItem> GetSummaryItems(string summaryName)
        {
            return summaries.FirstOrDefault(summary => summary.Name == summaryName)?.Items.Take(8).ToList()
                ?? [];
        }

        private string GetViewButtonClass(InsightView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private static string FormatInsightMode(InsightMode mode)
        {
            return mode == InsightMode.Agent ? "Agent insights" : "Built-in view";
        }

        private IReadOnlyList<PieChartItem> BuildPieChartItems()
        {
            var items = TopSummaryItems
                .Where(item => item.Amount > 0m)
                .Take(8)
                .ToList();

            var total = items.Sum(item => item.Amount);
            if (total <= 0m)
            {
                return [];
            }

            var colors = new[] { "#050505", "#3b3b3b", "#686868", "#8f8f8f", "#b5b5b5", "#d7d7d7", "#eeeeee", "#242424" };

            return items
                .Select((item, index) => new PieChartItem(
                    item.Name,
                    item.Amount,
                    colors[index % colors.Length],
                    $"{item.Amount / total:P1}"))
                .ToList();
        }

        private string BuildPieChartGradient()
        {
            var items = PieChartItems;
            if (items.Count == 0)
            {
                return "#f4f4f4 0deg 360deg";
            }

            var total = items.Sum(item => item.Amount);
            var start = 0m;
            var segments = new List<string>();

            foreach (var item in items)
            {
                var end = start + item.Amount / total * 360m;
                segments.Add($"{item.Color} {start.ToString("0.##", CultureInfo.InvariantCulture)}deg {end.ToString("0.##", CultureInfo.InvariantCulture)}deg");
                start = end;
            }

            return string.Join(", ", segments);
        }

        private IReadOnlyList<CashflowPoint> BuildCashflowPoints()
        {
            var monthly = transactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .OrderBy(group => group.Key)
                .Select(group => new
                {
                    Month = group.Key,
                    MoneyIn = group.Sum(transaction => transaction.MoneyIn ?? 0m),
                    MoneyOut = group.Sum(transaction => transaction.MoneyOut ?? 0m)
                })
                .TakeLast(8)
                .ToList();

            if (monthly.Count == 0)
            {
                return [];
            }

            var max = monthly
                .SelectMany(point => new[] { point.MoneyIn, point.MoneyOut })
                .DefaultIfEmpty(0m)
                .Max();

            var netMax = monthly
                .Select(point => Math.Abs(point.MoneyIn - point.MoneyOut))
                .DefaultIfEmpty(0m)
                .Max();

            return monthly
                .Select(point => new CashflowPoint(
                    point.Month.ToString("MMM", CultureInfo.InvariantCulture),
                    ToChartHeight(point.MoneyIn, max),
                    ToChartHeight(point.MoneyOut, max),
                    ToChartHeight(Math.Abs(point.MoneyIn - point.MoneyOut), netMax),
                    point.MoneyIn,
                    point.MoneyOut,
                    point.MoneyIn - point.MoneyOut))
                .ToList();
        }

        private IReadOnlyList<ChartAxisLabel> BuildCashflowAxisLabels()
        {
            var max = GetMonthlyCashflowMax();

            return
            [
                new ChartAxisLabel(FormatCompactCurrency(max), "100%"),
                new ChartAxisLabel(FormatCompactCurrency(max / 2m), "50%"),
                new ChartAxisLabel(FormatCompactCurrency(0m), "0%")
            ];
        }

        private IReadOnlyList<ChartAxisLabel> BuildNetMovementAxisLabels()
        {
            var max = CashflowPoints
                .Select(point => Math.Abs(point.NetMovement))
                .DefaultIfEmpty(0m)
                .Max();

            return
            [
                new ChartAxisLabel(FormatCompactCurrency(max), "100%"),
                new ChartAxisLabel(FormatCompactCurrency(max / 2m), "50%"),
                new ChartAxisLabel(FormatCompactCurrency(0m), "0%")
            ];
        }

        private IReadOnlyList<ChartAxisLabel> BuildBalanceAxisLabels()
        {
            var max = BalancePoints
                .Select(point => Math.Abs(point.Balance))
                .DefaultIfEmpty(0m)
                .Max();

            return
            [
                new ChartAxisLabel(FormatCompactCurrency(max), "100%"),
                new ChartAxisLabel(FormatCompactCurrency(max / 2m), "50%"),
                new ChartAxisLabel(FormatCompactCurrency(0m), "0%")
            ];
        }

        private IReadOnlyList<BalancePoint> BuildBalancePoints()
        {
            var monthly = transactions
                .Where(transaction => transaction.Balance.HasValue)
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .OrderBy(group => group.Key)
                .Select(group => new
                {
                    Month = group.Key,
                    Balance = group.OrderBy(transaction => transaction.Date).Last().Balance ?? 0m
                })
                .TakeLast(8)
                .ToList();

            var max = monthly.Select(point => Math.Abs(point.Balance)).DefaultIfEmpty(0m).Max();

            return monthly
                .Select(point => new BalancePoint(
                    point.Month.ToString("MMM", CultureInfo.InvariantCulture),
                    ToChartHeight(Math.Abs(point.Balance), max),
                    point.Balance))
                .ToList();
        }

        private decimal GetMonthlyCashflowMax()
        {
            return transactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .SelectMany(group => new[]
                {
                    group.Sum(transaction => transaction.MoneyIn ?? 0m),
                    group.Sum(transaction => transaction.MoneyOut ?? 0m)
                })
                .DefaultIfEmpty(0m)
                .Max();
        }

        private static string ToChartHeight(decimal value, decimal max)
        {
            if (max <= 0m || value <= 0m)
            {
                return "4";
            }

            var height = Math.Max(8m, Math.Round(value / max * 100m, 2));
            return height.ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatCurrency(decimal value)
        {
            var amount = Math.Abs(value).ToString("N2", CurrencyCulture);
            return value < 0m ? $"(R{amount})" : $"R{amount}";
        }

        private static string FormatCompactCurrency(decimal value)
        {
            if (value >= 1_000_000m)
            {
                return string.Format(CurrencyCulture, "R{0:0.#}m", value / 1_000_000m);
            }

            if (value >= 1_000m)
            {
                return string.Format(CurrencyCulture, "R{0:0.#}k", value / 1_000m);
            }

            return string.Format(CurrencyCulture, "R{0:0}", value);
        }

        private static string FormatOptionalCurrency(decimal? value)
        {
            return value.HasValue ? FormatCurrency(value.Value) : "-";
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool IsCapitecTransactionAccount(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                (value.Contains("transa", StringComparison.OrdinalIgnoreCase) ||
                 value.Contains("main", StringComparison.OrdinalIgnoreCase));
        }

        private static void AddColumn(RenderTreeBuilder builder, int sequence, string width)
        {
            builder.OpenElement(sequence, "col");
            builder.AddAttribute(sequence + 100, "style", $"width: {width};");
            builder.CloseElement();
        }

        private enum InsightProvider
        {
            Capitec,
            Discovery
        }

        private enum InsightView
        {
            Overview,
            Transactions,
            PieChart
        }

        private enum InsightMode
        {
            BuiltIn,
            Agent
        }

        private enum InsightGraphType
        {
            Cashflow,
            MoneyOutCategories,
            MoneyInCategories,
            FeeCategories,
            NetMovement,
            BalanceTrend
        }

        private sealed record SortOption(string Value, string Label);

        private sealed record InsightMetric(string Label, string Value);

        private sealed record CashflowPoint(
            string Label,
            string MoneyInHeight,
            string MoneyOutHeight,
            string NetMovementHeight,
            decimal MoneyIn,
            decimal MoneyOut,
            decimal NetMovement);

        private sealed record ChartAxisLabel(string Label, string Bottom);

        private sealed record BalancePoint(
            string Label,
            string Height,
            decimal Balance);

        private sealed record PieChartItem(
            string Name,
            decimal Amount,
            string Color,
            string PercentageText);

        private sealed record InsightTransactionRow(
            DateTime Date,
            string Description,
            string Category,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee,
            decimal? Balance);
    }
}
