using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Rules;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using System.Globalization;

namespace KMLabs.ZakaInsights.Web.Features.Insights.Pages
{
    public partial class Insights
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private InsightProvider selectedProvider = InsightProvider.Capitec;
        private HashSet<string> selectedAccountNumbers = new(StringComparer.OrdinalIgnoreCase);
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
        private bool isCategoryDialogOpen;
        private bool isDeleteCategoryDialogOpen;
        private bool isCategoryRuleCategoryDropdownOpen;
        private bool isCategoryRuleDescriptionDropdownOpen;
        private bool showCategoryRules = true;
        private InsightMode insightMode = InsightMode.BuiltIn;
        private InsightView activeView = InsightView.Overview;
        private TransactionSubView transactionSubView = TransactionSubView.List;
        private InsightGraphType selectedGraphType = InsightGraphType.Cashflow;
        private DailySpendGraphView dailySpendGraphView = DailySpendGraphView.Bar;
        private string? agentInstruction;
        private int? selectedCategoryId;
        private int? editingCategoryId;
        private string? categoryName;
        private string? categoryRuleProvider;
        private string? categoryRuleCategory;
        private string? categoryRuleDescription;
        private DescriptionMatchType? categoryRuleDescriptionMatchType;
        private string? categoryRuleCategorySearch;
        private string? categoryRuleDescriptionSearch;
        private string? categoryActionErrorMessage;
        private TransactionCategory? categoryPendingDeletion;
        private CategoryBasis categoryBasis = CategoryBasis.CustomRules;
        private List<int> componentCategoryIds = [];

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        private readonly ApexCharts.ApexChartOptions<CashflowPoint> cashflowChartOptions = ZakaApexChartOptions.Currency<CashflowPoint>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> categoryChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> topCategoriesChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> breakdownChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> dailySpendChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> averageTransactionChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<BalancePoint> balanceChartOptions = ZakaApexChartOptions.Currency<BalancePoint>();

        private IReadOnlyList<BankAccountInfo> accountOptions = Array.Empty<BankAccountInfo>();
        private IReadOnlyList<TransactionSummary> summaries = Array.Empty<TransactionSummary>();
        private IReadOnlyList<InsightTransactionRow> transactions = Array.Empty<InsightTransactionRow>();
        private IReadOnlyList<InsightTransactionRow> selectedCategoryTransactions = Array.Empty<InsightTransactionRow>();
        private IReadOnlyList<TransactionCategory> transactionCategories = Array.Empty<TransactionCategory>();
        private IReadOnlyList<TransactionCategoryRuleOptions> categoryRuleOptions = Array.Empty<TransactionCategoryRuleOptions>();
        private List<SaveTransactionCategoryRuleRequest> categoryRules = [];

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
            InsightView.Breakdown => SelectedSummaryName,
            _ => "Built-in insights"
        };

        private string DateRangeLabel => BuildDateRangeLabel();

        private IReadOnlyList<TransactionSummaryItem> TopSummaryItems =>
            SelectedSummary?.Items.OrderByDescending(item => item.Amount).ToList() ?? [];

        private IReadOnlyList<TransactionSummaryItem> TopSummaryChartItems =>
            TopSummaryItems.Take(6).ToList();

        private IReadOnlyList<TransactionSummaryItem> BreakdownChartItems =>
            SelectedSummary?.Items.OrderByDescending(item => item.Amount).ToList() ?? [];

        private IReadOnlyList<string> ClassificationOptions =>
            summaries
                .SelectMany(summary => summary.Items.Select(item => item.Name))
                .Concat(transactions.Select(transaction => transaction.Category))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name)
                .ToList();

        private IReadOnlyList<string> TransactionTypeOptions =>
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

        private IReadOnlyList<MonthlyMetricPoint> MonthlyMetricPoints => BuildMonthlyMetricPoints();

        private IReadOnlyList<ChartAxisLabel> MonthlyMetricAxisLabels => BuildMonthlyMetricAxisLabels();

        private IReadOnlyList<MonthlyMetricPoint> DailySpendPoints => BuildDailySpendPoints();

        private IReadOnlyList<ChartAxisLabel> DailySpendAxisLabels => BuildDailySpendAxisLabels();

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

        private IReadOnlyList<CategoryTransactionGroup> CategoryTransactionGroups => BuildCategoryTransactionGroups();

        private TransactionCategory? SelectedTransactionCategory =>
            transactionCategories.FirstOrDefault(category => category.Id == selectedCategoryId) ??
            VisibleTransactionCategories.FirstOrDefault();

        private IReadOnlyList<TransactionCategory> VisibleTransactionCategories =>
            transactionCategories
                .OrderBy(category => category.Name)
                .ToList();

        private CategoryTransactionGroup? SelectedCategoryTransactionGroup =>
            SelectedTransactionCategory == null
                ? null
                : new CategoryTransactionGroup(
                    SelectedTransactionCategory,
                    SelectedTransactionCategory.Name,
                    selectedCategoryTransactions.ToList());

        private string CategoryDialogTitle => editingCategoryId.HasValue ? "Edit category" : "New category";

        private bool IsAddCategoryRuleDisabled =>
            string.IsNullOrWhiteSpace(categoryRuleProvider) ||
            !categoryRuleDescriptionMatchType.HasValue ||
            (string.IsNullOrWhiteSpace(categoryRuleCategory) &&
                string.IsNullOrWhiteSpace(categoryRuleDescription));

        private bool IsSaveCategoryDisabled =>
            string.IsNullOrWhiteSpace(categoryName) ||
            (categoryBasis == CategoryBasis.CustomRules && categoryRules.Count == 0) ||
            (categoryBasis == CategoryBasis.Categories && componentCategoryIds.Count == 0);

        private bool IsCustomRuleCategory => categoryBasis == CategoryBasis.CustomRules;

        private bool IsComponentCategory => categoryBasis == CategoryBasis.Categories;

        private IReadOnlyList<TransactionCategory> ComponentCategoryOptions
        {
            get
            {
                var currentId = editingCategoryId;
                var selectedIds = componentCategoryIds.ToHashSet();

                return transactionCategories
                    .Where(category => !currentId.HasValue || category.Id != currentId.Value)
                    .Where(category => !selectedIds.Contains(category.Id))
                    .OrderBy(category => category.Name)
                    .ToList();
            }
        }

        private IReadOnlyList<TransactionCategory> SelectedComponentCategories =>
            transactionCategories
                .Where(category => componentCategoryIds.Contains(category.Id))
                .OrderBy(category => category.Name)
                .ToList();

        private IReadOnlyList<string> CategoryRuleCategoryOptions => categoryRuleOptions
            .Where(option => string.Equals(option.Provider, categoryRuleProvider, StringComparison.OrdinalIgnoreCase))
            .SelectMany(option => option.TransactionTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();

        private IReadOnlyList<string> CategoryRuleDescriptionOptions => categoryRuleOptions
            .Where(option => string.Equals(option.Provider, categoryRuleProvider, StringComparison.OrdinalIgnoreCase))
            .SelectMany(option =>
                string.IsNullOrWhiteSpace(categoryRuleCategory)
                    ? option.Descriptions
                    : option.DescriptionsByTransactionType
                        .Where(group => string.Equals(group.Category, categoryRuleCategory, StringComparison.OrdinalIgnoreCase))
                        .SelectMany(group => group.Descriptions))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();

        private IReadOnlyList<string> FilteredCategoryRuleCategoryOptions => FilterOptions(
            CategoryRuleCategoryOptions,
            categoryRuleCategorySearch).ToList();

        private IReadOnlyList<string> FilteredCategoryRuleDescriptionOptions => FilterOptions(
            CategoryRuleDescriptionOptions,
            categoryRuleDescriptionSearch).ToList();

        private bool IsCategoryRuleDescriptionExactMatch =>
            categoryRuleDescriptionMatchType == DescriptionMatchType.Equals;

        private string SelectedGraphTitle => selectedGraphType switch
        {
            InsightGraphType.MoneyOutCategories => "Money out by category",
            InsightGraphType.MoneyInCategories => "Money in by category",
            InsightGraphType.FeeCategories => "Fees by category",
            InsightGraphType.NetMovement => "Net movement over time",
            InsightGraphType.DailySpend => "Daily spend",
            InsightGraphType.BalanceTrend => "Balance trend",
            InsightGraphType.TransactionVolume => "Transactions per month",
            InsightGraphType.AverageTransaction => "Average transaction value",
            _ => "Cashflow over time"
        };

        private string GetInsightGraphMinWidth()
        {
            var pointCount = selectedGraphType switch
            {
                InsightGraphType.DailySpend => DailySpendPoints.Count,
                InsightGraphType.TransactionVolume or InsightGraphType.AverageTransaction => MonthlyMetricPoints.Count,
                InsightGraphType.BalanceTrend => BalancePoints.Count,
                _ when IsCategoryGraph => CategoryGraphItems.Count,
                _ => CashflowPoints.Count
            };

            var widthPerPoint = selectedGraphType == InsightGraphType.DailySpend ? 42 : 56;
            return $"{Math.Max(620, pointCount * widthPerPoint)}px";
        }

        private int TransactionColumnCount => selectedProvider == InsightProvider.Capitec ? 7 : 6;

        private RenderFragment TransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "110px");
            AddColumn(builder, 1, selectedProvider == InsightProvider.Capitec ? "43%" : "42%");
            AddColumn(builder, 2, "18%");

            if (selectedProvider == InsightProvider.Capitec)
            {
                AddColumn(builder, 3, "140px");
                AddColumn(builder, 4, "140px");
                AddColumn(builder, 5, "120px");
                AddColumn(builder, 6, "150px");
            }
            else
            {
                AddColumn(builder, 3, "150px");
                AddColumn(builder, 4, "140px");
                AddColumn(builder, 5, "140px");
            }
        };

        private RenderFragment CategoryTransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "120px");
            AddColumn(builder, 1, "110px");
            AddColumn(builder, 2, "34%");
            AddColumn(builder, 3, "17%");
            AddColumn(builder, 4, "130px");
            AddColumn(builder, 5, "130px");
            AddColumn(builder, 6, "120px");
            AddColumn(builder, 7, "140px");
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
            await LoadInsightsAsync();
            await LoadCategorizationAsync();
        }

        private async Task OnProviderChanged(InsightProvider provider)
        {
            selectedProvider = provider;
            selectedAccountNumbers.Clear();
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

        private async Task OnAccountsChanged(IEnumerable<string> selectedAccounts)
        {
            SetSelectedAccounts(selectedAccounts);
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

        private Task OnClassificationChanged(string? value)
        {
            classification = Clean(value);
            return Task.CompletedTask;
        }

        private Task<IEnumerable<string>> SearchClassificationsAsync(string? value, CancellationToken ct)
        {
            var options = ClassificationOptions.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(value))
            {
                var search = value.Trim();
                options = options.Where(option => option.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            return Task.FromResult(options);
        }

        private Task OnTransactionTypeChanged(string? value)
        {
            transactionType = Clean(value);
            return Task.CompletedTask;
        }

        private Task<IEnumerable<string>> SearchTransactionTypesAsync(string? value, CancellationToken ct)
        {
            var options = TransactionTypeOptions.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(value))
            {
                var search = value.Trim();
                options = options.Where(option => option.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            return Task.FromResult(options);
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

        private async Task SetTransactionSubView(TransactionSubView view)
        {
            transactionSubView = view;

            if (transactionSubView == TransactionSubView.Categories)
            {
                await LoadSelectedCategoryTransactionsAsync();
            }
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

        private void SetDailySpendGraphView(DailySpendGraphView view)
        {
            dailySpendGraphView = view;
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

                if (!accountOptions.Any() || selectedAccountNumbers.Count == 0)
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
                AccountNumbers = Clean(selectedAccountNumbers),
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

            var transactionResults = await ZakaInsightsClient
                .PostAsync<CapitecBankTransactionFilter, IReadOnlyList<CapitecBankTransaction>>(
                    "api/capitec-bank/transactions",
                    filter);
            var summaryResults = await ZakaInsightsClient
                .PostAsync<CapitecBankTransactionFilter, IReadOnlyList<TransactionSummary>>(
                    "api/capitec-bank/transactions/summaries",
                    filter);

            transactions = transactionResults
                .Select(transaction => new InsightTransactionRow(
                    "Capitec",
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification,
                    string.Empty,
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
                ? await ZakaInsightsClient.GetAsync<IReadOnlyList<BankAccountInfo>>("api/capitec-bank/accounts")
                : await ZakaInsightsClient.GetAsync<IReadOnlyList<BankAccountInfo>>("api/discovery-bank/accounts");

            hasLoadedAccounts = true;

            if (accountOptions.Count == 0)
            {
                selectedAccountNumbers.Clear();
                accountType = null;
                return;
            }

            var validAccountNumbers = accountOptions
                .Select(account => account.AccountNumber)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            selectedAccountNumbers.RemoveWhere(accountNumber => !validAccountNumbers.Contains(accountNumber));

            if (selectedAccountNumbers.Count == 0)
            {
                SetSelectedAccounts(GetDefaultAccounts().Select(account => account.AccountNumber));
                return;
            }

            SetSelectedAccounts(selectedAccountNumbers);
        }

        private async Task LoadDiscoveryInsightsAsync()
        {
            var filter = new DiscoveryBankTransactionFilter
            {
                AccountNumbers = Clean(selectedAccountNumbers),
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

            var transactionResults = await ZakaInsightsClient
                .PostAsync<DiscoveryBankTransactionFilter, IReadOnlyList<DiscoveryBankTransaction>>(
                    "api/discovery-bank/transactions",
                    filter);
            var summaryResults = await ZakaInsightsClient
                .PostAsync<DiscoveryBankTransactionFilter, IReadOnlyList<TransactionSummary>>(
                    "api/discovery-bank/transactions/summaries",
                    filter);

            transactions = transactionResults
                .Select(transaction => new InsightTransactionRow(
                    "Discovery",
                    transaction.Date,
                    transaction.Details,
                    transaction.Type,
                    transaction.ImportSource,
                    transaction.IsCredit ? transaction.Amount : null,
                    transaction.IsCredit ? null : transaction.Amount,
                    null,
                    null))
                .ToList();

            summaries = summaryResults;
        }

        private async Task LoadCategorizationAsync()
        {
            try
            {
                transactionCategories = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategory>>("api/transaction-categories");
                categoryRuleOptions = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategoryRuleOptions>>("api/transaction-categories/rule-options");

                if (selectedCategoryId.HasValue &&
                    transactionCategories.All(category => category.Id != selectedCategoryId.Value))
                {
                    selectedCategoryId = null;
                }

                selectedCategoryId ??= transactionCategories.FirstOrDefault()?.Id;
                await LoadSelectedCategoryTransactionsAsync();
            }
            catch (Exception ex)
            {
                categoryActionErrorMessage = ex.Message;
            }
        }

        private async Task ClearFiltersAsync()
        {
            var currentAccountNumbers = selectedAccountNumbers.ToList();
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

            if (currentAccountNumbers.Count > 0)
            {
                SetSelectedAccounts(currentAccountNumbers);
            }
            else if (accountOptions.Any())
            {
                SetSelectedAccounts(GetDefaultAccounts().Select(account => account.AccountNumber));
            }

            await LoadInsightsAsync();
        }

        private void SetSelectedAccounts(IEnumerable<string> selectedAccounts)
        {
            selectedAccountNumbers = selectedAccounts
                .Select(Clean)
                .Where(accountNumber => accountNumber != null)
                .Select(accountNumber => accountNumber!)
                .Where(accountNumber => accountOptions.Any(account =>
                    string.Equals(account.AccountNumber, accountNumber, StringComparison.OrdinalIgnoreCase)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selectedAccountTypes = accountOptions
                .Where(account => selectedAccountNumbers.Contains(account.AccountNumber))
                .Select(account => account.AccountType)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            accountType = selectedAccountTypes.Count == 1 ? selectedAccountTypes[0] : null;
        }

        private IReadOnlyList<BankAccountInfo> GetDefaultAccounts()
        {
            if (selectedProvider == InsightProvider.Capitec)
            {
                var transactionAccounts = accountOptions
                    .Where(account => IsCapitecTransactionAccount(account.AccountType))
                    .ToList();

                return transactionAccounts.Count > 0 ? transactionAccounts : accountOptions;
            }

            return accountOptions;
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

        private string WorkspacePanelClass =>
            activeView == InsightView.Transactions && transactionSubView == TransactionSubView.Categories
                ? "insight-panel insights-workspace-panel category-workspace-panel"
                : "insight-panel insights-workspace-panel";

        private string GetDailySpendGraphButtonClass(DailySpendGraphView view)
        {
            return dailySpendGraphView == view ? "active-view-button" : string.Empty;
        }

        private string GetTransactionSubViewButtonClass(TransactionSubView view)
        {
            return transactionSubView == view ? "active-view-button" : string.Empty;
        }

        private string GetCategoryCardClass(TransactionCategory category)
        {
            return SelectedTransactionCategory?.Id == category.Id ? "selected" : string.Empty;
        }

        private async Task SelectTransactionCategory(int categoryId)
        {
            selectedCategoryId = categoryId;
            await LoadSelectedCategoryTransactionsAsync();
        }

        private async Task SelectParentTransactionCategory(int parentCategoryId)
        {
            if (parentCategoryId <= 0)
            {
                return;
            }

            await SelectTransactionCategory(parentCategoryId);
        }

        private static string GetCategoryRuleSectionLabel(TransactionCategory category)
        {
            if (category.Parents.Count > 0)
            {
                return "Parent category";
            }

            return category.Components.Count > 0 ? "Child categories" : "Rules";
        }

        private static int GetCategoryRuleSectionCount(TransactionCategory category)
        {
            if (category.Parents.Count > 0)
            {
                return category.Parents.Count + category.Rules.Count;
            }

            return category.Components.Count > 0 ? category.Components.Count : category.Rules.Count;
        }

        private static string FormatCategoryRuleLabel(SaveTransactionCategoryRuleRequest rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionValue) ? null : $"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            return $"{rule.Provider} + {string.Join(" + ", parts)}";
        }

        private static string FormatCategoryRuleMatch(TransactionCategoryRule rule)
        {
            return (string.IsNullOrWhiteSpace(rule.Category), string.IsNullOrWhiteSpace(rule.DescriptionValue)) switch
            {
                (false, false) => "Category + description",
                (false, true) => "Category",
                (true, false) => "Description",
                _ => "Rule"
            };
        }

        private static string FormatCategoryRuleValue(TransactionCategoryRule rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionValue) ? null : $"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            return string.Join(" + ", parts);
        }

        private void OpenCreateCategoryDialog()
        {
            editingCategoryId = null;
            categoryName = null;
            categoryRules = [];
            componentCategoryIds = [];
            categoryBasis = CategoryBasis.CustomRules;
            ClearCategoryRuleForm();
            categoryActionErrorMessage = null;
            isCategoryDialogOpen = true;
        }

        private void OpenEditCategoryDialog(TransactionCategory category)
        {
            editingCategoryId = category.Id;
            categoryName = category.Name;
            categoryRules = category.Rules
                .Select(rule => new SaveTransactionCategoryRuleRequest(
                    rule.Provider,
                    rule.Category,
                    rule.DescriptionValue,
                    rule.DescriptionMatchType))
                .ToList();
            componentCategoryIds = category.Components
                .Select(component => component.CategoryId)
                .ToList();
            categoryBasis = componentCategoryIds.Count > 0
                ? CategoryBasis.Categories
                : CategoryBasis.CustomRules;
            ClearCategoryRuleForm();
            categoryActionErrorMessage = null;
            isCategoryDialogOpen = true;
        }

        private void CloseCategoryDialog()
        {
            isCategoryDialogOpen = false;
            editingCategoryId = null;
            categoryActionErrorMessage = null;
            componentCategoryIds = [];
            categoryBasis = CategoryBasis.CustomRules;
            ClearCategoryRuleForm();
        }

        private async Task SaveCategoryAsync()
        {
            if (IsSaveCategoryDisabled)
            {
                return;
            }

            categoryActionErrorMessage = null;

            try
            {
                var request = new SaveTransactionCategoryRequest(
                    categoryName?.Trim() ?? string.Empty,
                    IsCustomRuleCategory ? categoryRules : [],
                    IsComponentCategory ? componentCategoryIds : []);

                if (editingCategoryId.HasValue)
                {
                    await ZakaInsightsClient.PutAsync<SaveTransactionCategoryRequest, TransactionCategory>(
                        $"api/transaction-categories/{editingCategoryId.Value}",
                        request);
                }
                else
                {
                    await ZakaInsightsClient.PostAsync<SaveTransactionCategoryRequest, TransactionCategory>(
                        "api/transaction-categories",
                        request);
                }

                isCategoryDialogOpen = false;
                await LoadCategorizationAsync();
                selectedCategoryId = transactionCategories
                    .FirstOrDefault(category => string.Equals(category.Name, request.Name, StringComparison.OrdinalIgnoreCase))
                    ?.Id ?? selectedCategoryId;
            }
            catch (Exception ex)
            {
                categoryActionErrorMessage = ex.Message;
            }
        }

        private void OpenDeleteCategoryDialog(TransactionCategory category)
        {
            categoryPendingDeletion = category;
            categoryActionErrorMessage = null;
            isDeleteCategoryDialogOpen = true;
        }

        private void CloseDeleteCategoryDialog()
        {
            isDeleteCategoryDialogOpen = false;
            categoryPendingDeletion = null;
            categoryActionErrorMessage = null;
        }

        private async Task ConfirmDeleteCategoryAsync()
        {
            if (categoryPendingDeletion == null)
            {
                return;
            }

            categoryActionErrorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync($"api/transaction-categories/{categoryPendingDeletion.Id}");
                isDeleteCategoryDialogOpen = false;
                categoryPendingDeletion = null;
                await LoadCategorizationAsync();
                await LoadSelectedCategoryTransactionsAsync();
            }
            catch (Exception ex)
            {
                categoryActionErrorMessage = ex.Message;
            }
        }

        private void AddCategoryRule()
        {
            if (IsAddCategoryRuleDisabled)
            {
                return;
            }

            categoryRules.Add(new SaveTransactionCategoryRuleRequest(
                categoryRuleProvider?.Trim() ?? string.Empty,
                Clean(categoryRuleCategory),
                Clean(categoryRuleDescription),
                categoryRuleDescriptionMatchType!.Value));

            ClearCategoryRuleForm();
        }

        private void OnCategoryBasisChanged(CategoryBasis basis)
        {
            categoryBasis = basis;
            categoryActionErrorMessage = null;
            ClearCategoryRuleForm();

            if (IsCustomRuleCategory)
            {
                componentCategoryIds = [];
            }
            else
            {
                categoryRules = [];
            }
        }

        private void AddComponentCategory(int categoryId)
        {
            if (categoryId <= 0 || componentCategoryIds.Contains(categoryId))
            {
                return;
            }

            componentCategoryIds.Add(categoryId);
            categoryRules = [];
            categoryBasis = CategoryBasis.Categories;
        }

        private void RemoveComponentCategory(int categoryId)
        {
            componentCategoryIds.Remove(categoryId);
        }

        private void RemoveCategoryRule(SaveTransactionCategoryRuleRequest rule)
        {
            categoryRules.Remove(rule);
        }

        private void OnCategoryRuleProviderChanged(string value)
        {
            categoryRuleProvider = Clean(value);
            categoryRuleCategory = null;
            categoryRuleDescription = null;
            categoryRuleDescriptionMatchType = null;
            categoryRuleCategorySearch = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleCategoryDropdownOpen = false;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private void ToggleCategoryRuleCategoryDropdown()
        {
            if (string.IsNullOrWhiteSpace(categoryRuleProvider) || !IsCategoryRuleDescriptionExactMatch)
            {
                return;
            }

            isCategoryRuleCategoryDropdownOpen = !isCategoryRuleCategoryDropdownOpen;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private void ToggleCategoryRuleDescriptionDropdown()
        {
            if (string.IsNullOrWhiteSpace(categoryRuleProvider))
            {
                return;
            }

            isCategoryRuleDescriptionDropdownOpen = !isCategoryRuleDescriptionDropdownOpen;
            isCategoryRuleCategoryDropdownOpen = false;
        }

        private void OnCategoryRuleDescriptionMatchTypeChanged(DescriptionMatchType? value)
        {
            categoryRuleDescriptionMatchType = value;
            categoryRuleDescription = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private void SelectCategoryRuleCategory(string value)
        {
            categoryRuleCategory = value;
            categoryRuleDescription = null;
            categoryRuleCategorySearch = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleCategoryDropdownOpen = false;
        }

        private void SelectCategoryRuleDescription(string value)
        {
            categoryRuleDescription = value;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private void ToggleCategoryRules()
        {
            showCategoryRules = !showCategoryRules;
        }

        private void ClearCategoryRuleForm()
        {
            categoryRuleProvider = null;
            categoryRuleCategory = null;
            categoryRuleDescription = null;
            categoryRuleDescriptionMatchType = null;
            categoryRuleCategorySearch = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleCategoryDropdownOpen = false;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private IReadOnlyList<CategoryTransactionGroup> BuildCategoryTransactionGroups()
        {
            var groups = transactionCategories
                .Select(category => new CategoryTransactionGroup(
                    category,
                    category.Name,
                    new List<InsightTransactionRow>()))
                .ToList();

            var uncategorized = new List<InsightTransactionRow>();

            foreach (var transaction in transactions)
            {
                var group = groups.FirstOrDefault(item => MatchesCategory(item.Category!, transaction));

                if (group == null)
                {
                    uncategorized.Add(transaction);
                }
                else
                {
                    group.Transactions.Add(transaction);
                }
            }

            var result = groups
                .Where(group => group.Transactions.Count > 0)
                .OrderBy(group => group.Name)
                .ToList();

            if (uncategorized.Count > 0)
            {
                result.Add(new CategoryTransactionGroup(null, "Uncategorized", uncategorized));
            }

            return result;
        }

        private CategoryTransactionGroup BuildCategoryTransactionGroup(TransactionCategory category)
        {
            var categoryTransactions = transactions
                .Where(transaction => MatchesCategory(category, transaction))
                .ToList();

            return new CategoryTransactionGroup(category, category.Name, categoryTransactions);
        }

        private async Task LoadSelectedCategoryTransactionsAsync()
        {
            try
            {
                if (SelectedTransactionCategory == null)
                {
                    selectedCategoryTransactions = [];
                    return;
                }

                var categoryTransactions = new List<InsightTransactionRow>();

                foreach (var rule in GetEffectiveCategoryRules(SelectedTransactionCategory))
                {
                    if (string.Equals(rule.Provider, "Capitec", StringComparison.OrdinalIgnoreCase))
                    {
                        var filter = new CapitecBankTransactionFilter
                        {
                            FromDate = fromDate,
                            ToDate = toDate,
                            Classification = rule.Category,
                            Sort = new CapitecBankTransactionSort
                            {
                                SortBy = CapitecBankTransactionSortBy.Date,
                                Direction = TransactionSortDirection.Descending
                            }
                        };

                        var capitecTransactions = await ZakaInsightsClient
                            .PostAsync<CapitecBankTransactionFilter, IReadOnlyList<CapitecBankTransaction>>(
                                "api/capitec-bank/transactions",
                                filter);

                        categoryTransactions.AddRange(capitecTransactions
                            .Select(transaction => new InsightTransactionRow(
                                "Capitec",
                                transaction.Date,
                                transaction.Description,
                                transaction.Classification,
                                string.Empty,
                                transaction.MoneyIn,
                                transaction.MoneyOut.HasValue ? -transaction.MoneyOut.Value : null,
                                transaction.Fee.HasValue ? -transaction.Fee.Value : null,
                                transaction.Balance))
                            .Where(transaction => MatchesCategoryRule(rule, transaction)));
                    }
                    else if (string.Equals(rule.Provider, "Discovery", StringComparison.OrdinalIgnoreCase))
                    {
                        var filter = new DiscoveryBankTransactionFilter
                        {
                            FromDate = fromDate,
                            ToDate = toDate,
                            Type = rule.Category,
                            Sort = new DiscoveryBankTransactionSort
                            {
                                SortBy = DiscoveryBankTransactionSortBy.Date,
                                Direction = TransactionSortDirection.Descending
                            }
                        };

                        var discoveryTransactions = await ZakaInsightsClient
                            .PostAsync<DiscoveryBankTransactionFilter, IReadOnlyList<DiscoveryBankTransaction>>(
                                "api/discovery-bank/transactions",
                                filter);

                        categoryTransactions.AddRange(discoveryTransactions
                            .Select(transaction => new InsightTransactionRow(
                                "Discovery",
                                transaction.Date,
                                transaction.Details,
                                transaction.Type,
                                transaction.ImportSource,
                                transaction.IsCredit ? transaction.Amount : null,
                                transaction.IsCredit ? null : transaction.Amount,
                                null,
                                null))
                            .Where(transaction => MatchesCategoryRule(rule, transaction)));
                    }
                }

                selectedCategoryTransactions = categoryTransactions
                    .DistinctBy(transaction => new
                    {
                        transaction.Provider,
                        transaction.Date,
                        transaction.Description,
                        transaction.Category,
                        transaction.ImportSource,
                        transaction.MoneyIn,
                        transaction.MoneyOut,
                        transaction.Fee,
                        transaction.Balance
                    })
                    .OrderByDescending(transaction => transaction.Date)
                    .ThenBy(transaction => transaction.Description)
                    .ToList();
            }
            catch (Exception ex)
            {
                selectedCategoryTransactions = [];
                categoryActionErrorMessage = ex.Message;
            }
        }

        private IReadOnlyList<TransactionCategoryRule> GetEffectiveCategoryRules(TransactionCategory category)
        {
            return GetEffectiveCategoryRules(category, []);
        }

        private IReadOnlyList<TransactionCategoryRule> GetEffectiveCategoryRules(
            TransactionCategory category,
            HashSet<int> visitedCategoryIds)
        {
            if (!visitedCategoryIds.Add(category.Id))
            {
                return [];
            }

            if (category.Components.Count == 0)
            {
                return category.Rules;
            }

            return category.Components
                .Select(component => transactionCategories.FirstOrDefault(child => child.Id == component.CategoryId))
                .Where(child => child != null)
                .SelectMany(child => GetEffectiveCategoryRules(child!, visitedCategoryIds))
                .DistinctBy(rule => rule.Id)
                .ToList();
        }

        private bool MatchesCategory(TransactionCategory category, InsightTransactionRow transaction)
        {
            if (category.Components.Count > 0)
            {
                return category.Components.Any(component =>
                    transactionCategories.FirstOrDefault(child => child.Id == component.CategoryId) is { } childCategory &&
                    MatchesCategory(childCategory, transaction));
            }

            return category.Rules.Any(rule => MatchesCategoryRule(rule, transaction));
        }

        private static bool MatchesCategoryRule(TransactionCategoryRule rule, InsightTransactionRow transaction)
        {
            if (!string.Equals(rule.Provider, transaction.Provider, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(rule.Category) &&
                !string.Equals(transaction.Category, rule.Category, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!DescriptionMatches(rule, transaction.Description))
            {
                return false;
            }

            return true;
        }

        private static bool DescriptionMatches(TransactionCategoryRule rule, string description)
        {
            if (string.IsNullOrWhiteSpace(rule.DescriptionValue))
            {
                return true;
            }

            var value = rule.DescriptionValue.Trim();
            return rule.DescriptionMatchType switch
            {
                DescriptionMatchType.Equals => string.Equals(description, value, StringComparison.OrdinalIgnoreCase),
                DescriptionMatchType.NotContains => !description.Contains(value, StringComparison.OrdinalIgnoreCase),
                _ => description.Contains(value, StringComparison.OrdinalIgnoreCase)
            };
        }

        private static string FormatDescriptionMatchType(DescriptionMatchType matchType)
        {
            return matchType switch
            {
                DescriptionMatchType.Equals => "equals",
                DescriptionMatchType.NotContains => "does not contain",
                _ => "contains"
            };
        }

        private static IEnumerable<string> FilterOptions(IEnumerable<string> options, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return options;
            }

            return options.Where(option => option.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static string FormatInsightMode(InsightMode mode)
        {
            return mode == InsightMode.Agent ? "Agent insights" : "Built-in view";
        }

        private IReadOnlyList<CashflowPoint> BuildCashflowPoints()
        {
            var monthlyValues = transactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        MoneyIn = group.Sum(transaction => transaction.MoneyIn ?? 0m),
                        MoneyOut = group.Sum(transaction => transaction.MoneyOut ?? 0m)
                    });

            var monthly = GetGraphMonths()
                .Select(month =>
                {
                    var hasValue = monthlyValues.TryGetValue(month, out var value);

                    return new
                    {
                        Month = month,
                        MoneyIn = hasValue ? value!.MoneyIn : 0m,
                        MoneyOut = hasValue ? value!.MoneyOut : 0m
                    };
                })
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
                    FormatGraphMonth(point.Month),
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
            var monthlyValues = transactions
                .Where(transaction => transaction.Balance.HasValue)
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderBy(transaction => transaction.Date).Last().Balance ?? 0m);

            var monthly = GetGraphMonths()
                .Select(month => new
                {
                    Month = month,
                    Balance = monthlyValues.TryGetValue(month, out var balance) ? balance : 0m
                })
                .ToList();

            var max = monthly.Select(point => Math.Abs(point.Balance)).DefaultIfEmpty(0m).Max();

            return monthly
                .Select(point => new BalancePoint(
                    FormatGraphMonth(point.Month),
                    ToChartHeight(Math.Abs(point.Balance), max),
                    point.Balance))
                .ToList();
        }

        private IReadOnlyList<MonthlyMetricPoint> BuildMonthlyMetricPoints()
        {
            var monthlyValues = transactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => selectedGraphType == InsightGraphType.TransactionVolume
                        ? group.Count()
                        : group.Select(transaction =>
                                Math.Abs(transaction.MoneyIn ?? 0m) +
                                Math.Abs(transaction.MoneyOut ?? 0m) +
                                Math.Abs(transaction.Fee ?? 0m))
                            .DefaultIfEmpty(0m)
                            .Average());

            var monthly = GetGraphMonths()
                .Select(month => new
                {
                    Month = month,
                    Value = monthlyValues.TryGetValue(month, out var value) ? value : 0m
                })
                .ToList();

            var max = monthly.Select(point => point.Value).DefaultIfEmpty(0m).Max();

            return monthly
                .Select(point => new MonthlyMetricPoint(
                    FormatGraphMonth(point.Month),
                    ToChartHeight(point.Value, max),
                    point.Value,
                    $"{SelectedGraphTitle} {FormatGraphMetric(point.Value)}"))
                .ToList();
        }

        private IReadOnlyList<ChartAxisLabel> BuildMonthlyMetricAxisLabels()
        {
            var max = MonthlyMetricPoints
                .Select(point => point.Value)
                .DefaultIfEmpty(0m)
                .Max();

            return
            [
                new ChartAxisLabel(FormatGraphMetric(max), "100%"),
                new ChartAxisLabel(FormatGraphMetric(max / 2m), "50%"),
                new ChartAxisLabel(selectedGraphType == InsightGraphType.TransactionVolume ? "0" : FormatCompactCurrency(0m), "0%")
            ];
        }

        private IReadOnlyList<MonthlyMetricPoint> BuildDailySpendPoints()
        {
            var dailyValues = transactions
                .GroupBy(transaction => transaction.Date.Date)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(transaction =>
                        Math.Abs(transaction.MoneyOut ?? 0m) +
                        Math.Abs(transaction.Fee ?? 0m)));

            var daily = GetGraphDays()
                .Select(day => new
                {
                    Day = day,
                    Value = dailyValues.TryGetValue(day, out var value) ? value : 0m
                })
                .ToList();

            var max = daily.Select(point => point.Value).DefaultIfEmpty(0m).Max();

            return daily
                .Select(point => new MonthlyMetricPoint(
                    FormatGraphDay(point.Day),
                    ToChartHeight(point.Value, max),
                    point.Value,
                    $"Daily spend {FormatCurrency(point.Value)} on {point.Day:dd MMM yyyy}"))
                .ToList();
        }

        private IReadOnlyList<ChartAxisLabel> BuildDailySpendAxisLabels()
        {
            var max = DailySpendPoints
                .Select(point => point.Value)
                .DefaultIfEmpty(0m)
                .Max();

            return
            [
                new ChartAxisLabel(FormatCompactCurrency(max), "100%"),
                new ChartAxisLabel(FormatCompactCurrency(max / 2m), "50%"),
                new ChartAxisLabel(FormatCompactCurrency(0m), "0%")
            ];
        }

        private decimal GetMonthlyCashflowMax()
        {
            var monthlyValues = transactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => new
                    {
                        MoneyIn = group.Sum(transaction => transaction.MoneyIn ?? 0m),
                        MoneyOut = group.Sum(transaction => transaction.MoneyOut ?? 0m)
                    });

            return GetGraphMonths()
                .SelectMany(month =>
                {
                    if (!monthlyValues.TryGetValue(month, out var value))
                    {
                        return [0m, 0m];
                    }

                    return new[] { value.MoneyIn, value.MoneyOut };
                })
                .DefaultIfEmpty(0m)
                .Max();
        }

        private IReadOnlyList<DateTime> GetGraphMonths()
        {
            if (transactions.Count == 0)
            {
                return [];
            }

            var firstTransactionMonth = transactions.Min(transaction => transaction.Date);
            var lastTransactionMonth = transactions.Max(transaction => transaction.Date);
            var start = new DateTime((fromDate ?? firstTransactionMonth).Year, (fromDate ?? firstTransactionMonth).Month, 1);
            var endSource = toDate ?? lastTransactionMonth;
            var end = new DateTime(endSource.Year, endSource.Month, 1);

            if (end < start)
            {
                return [];
            }

            var months = new List<DateTime>();
            for (var month = start; month <= end; month = month.AddMonths(1))
            {
                months.Add(month);
            }

            return months;
        }

        private IReadOnlyList<DateTime> GetGraphDays()
        {
            if (transactions.Count == 0)
            {
                return [];
            }

            var firstTransactionDate = transactions.Min(transaction => transaction.Date).Date;
            var lastTransactionDate = transactions.Max(transaction => transaction.Date).Date;
            var start = (fromDate ?? firstTransactionDate).Date;
            var end = (toDate ?? lastTransactionDate).Date;

            if (end < start)
            {
                return [];
            }

            var days = new List<DateTime>();
            for (var day = start; day <= end; day = day.AddDays(1))
            {
                days.Add(day);
            }

            return days;
        }

        private string FormatGraphMonth(DateTime month)
        {
            var months = GetGraphMonths();
            var includeYear = months.Count > 12 || months.Select(item => item.Year).Distinct().Count() > 1;

            return month.ToString(includeYear ? "MMM yy" : "MMM", CultureInfo.InvariantCulture);
        }

        private string FormatGraphDay(DateTime day)
        {
            var days = GetGraphDays();
            var includeMonth = days.Count > DateTime.DaysInMonth(day.Year, day.Month) ||
                days.Select(item => item.Month).Distinct().Count() > 1 ||
                days.Select(item => item.Year).Distinct().Count() > 1;

            return day.ToString(includeMonth ? "dd MMM" : "dd", CultureInfo.InvariantCulture);
        }

        private string BuildDateRangeLabel()
        {
            DateTime? inferredFromDate = transactions.Count == 0
                ? null
                : transactions.Min(transaction => transaction.Date).Date;
            DateTime? inferredToDate = transactions.Count == 0
                ? null
                : transactions.Max(transaction => transaction.Date).Date;

            var effectiveFromDate = fromDate?.Date ?? inferredFromDate;
            var effectiveToDate = toDate?.Date ?? inferredToDate;

            return (effectiveFromDate, effectiveToDate) switch
            {
                ({ } from, { } to) when from == to => FormatDateRangeDate(from),
                ({ } from, { } to) => $"{FormatDateRangeDate(from)} - {FormatDateRangeDate(to)}",
                ({ } from, null) => $"From {FormatDateRangeDate(from)}",
                (null, { } to) => $"Until {FormatDateRangeDate(to)}",
                _ => "No transaction date range yet"
            };
        }

        private static string FormatDateRangeDate(DateTime date)
        {
            return date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string ToChartHeight(decimal value, decimal max)
        {
            if (max <= 0m || value <= 0m)
            {
                return "0";
            }

            var height = Math.Round(value / max * 100m, 2);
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

        private string FormatGraphMetric(decimal value)
        {
            return selectedGraphType == InsightGraphType.TransactionVolume
                ? value.ToString("N0", CultureInfo.InvariantCulture)
                : FormatCompactCurrency(value);
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static IReadOnlyList<string> Clean(IEnumerable<string> values)
        {
            return values
                .Select(Clean)
                .Where(value => value != null)
                .Select(value => value!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private string FormatSelectedAccounts(IReadOnlyList<string> selectedAccounts)
        {
            if (selectedAccounts.Count == 0)
            {
                return "Choose accounts";
            }

            if (selectedAccounts.Count == accountOptions.Count)
            {
                return "All accounts";
            }

            if (selectedAccounts.Count == 1)
            {
                var account = accountOptions.FirstOrDefault(item => item.AccountNumber == selectedAccounts[0]);
                return account is null ? selectedAccounts[0] : $"{account.AccountNumber} - {account.AccountType}";
            }

            return $"{selectedAccounts.Count} accounts";
        }

        private static bool IsCapitecTransactionAccount(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                (value.Contains("transa", StringComparison.OrdinalIgnoreCase) ||
                 value.Contains("main", StringComparison.OrdinalIgnoreCase));
        }

        private static void AddColumn(RenderTreeBuilder builder, int sequence, string width)
        {
            builder.OpenElement(0, "col");
            builder.AddAttribute(1, "style", $"width: {width};");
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
            Breakdown
        }

        private enum TransactionSubView
        {
            List,
            Categories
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
            DailySpend,
            BalanceTrend,
            TransactionVolume,
            AverageTransaction
        }

        private enum DailySpendGraphView
        {
            Bar,
            Movement
        }

        private enum CategoryBasis
        {
            CustomRules,
            Categories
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

        private sealed record MonthlyMetricPoint(
            string Label,
            string Height,
            decimal Value,
            string Title);

        private sealed record CategoryTransactionGroup(
            TransactionCategory? Category,
            string Name,
            List<InsightTransactionRow> Transactions)
        {
            public decimal MoneyInTotal => Transactions.Sum(transaction => transaction.MoneyIn ?? 0m);

            public decimal MoneyOutTotal => Transactions.Sum(transaction => transaction.MoneyOut ?? 0m);

            public decimal FeeTotal => Transactions.Sum(transaction => transaction.Fee ?? 0m);
        }

        private sealed record InsightTransactionRow(
            string Provider,
            DateTime Date,
            string Description,
            string Category,
            string ImportSource,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee,
            decimal? Balance);
    }
}
