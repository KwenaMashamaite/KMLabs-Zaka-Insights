using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Rules;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Insights.Services;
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

        [Inject]
        private IInsightsFilterState FilterState { get; set; } = default!;

        private InsightProvider selectedProvider = InsightProvider.Capitec;
        private HashSet<string> selectedAccountNumbers = new(StringComparer.OrdinalIgnoreCase);
        private string? accountType;
        private DateTime? fromDate = CurrentMonthStart;
        private DateTime? toDate = DateTime.Today;
        private DateTime? categoryFromDate = CurrentMonthStart;
        private DateTime? categoryToDate = DateTime.Today;
        private string? classification;
        private string? description;
        private bool? isCredit;
        private decimal? minimumAmount;
        private decimal? maximumAmount;
        private string sortBy = nameof(ZInTransactionSortBy.Date);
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
        private InsightGraphType selectedGraphType = InsightGraphType.Cashflow;
        private DailySpendGraphView dailySpendGraphView = DailySpendGraphView.Bar;
        private string? agentInstruction;
        private int? selectedCategoryId;
        private int? editingCategoryId;
        private int? editingCategoryRuleIndex;
        private string? categoryName;
        private HashSet<string> categoryRuleProviders = new(StringComparer.OrdinalIgnoreCase);
        private string? categoryRuleCategory;
        private string? categoryRuleDescription;
        private string? categoryRuleName;
        private DescriptionMatchType? categoryRuleDescriptionMatchType;
        private string? categoryRuleCategorySearch;
        private string? categoryRuleDescriptionSearch;
        private string? categoryActionErrorMessage;
        private TransactionCategory? categoryPendingDeletion;
        private CategoryBasis categoryBasis = CategoryBasis.CustomRules;
        private List<int> componentCategoryIds = [];

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private static DateTime CurrentMonthStart => new(DateTime.Today.Year, DateTime.Today.Month, 1);

        private readonly ApexCharts.ApexChartOptions<CashflowPoint> cashflowChartOptions = ZakaApexChartOptions.Currency<CashflowPoint>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> categoryChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> topCategoriesChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> breakdownChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> dailySpendChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> averageTransactionChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<BalancePoint> balanceChartOptions = ZakaApexChartOptions.Currency<BalancePoint>();
        private readonly ApexCharts.ApexChartOptions<CategoryBreakdownItem> categoryBreakdownChartOptions = ZakaApexChartOptions.Currency<CategoryBreakdownItem>();
        private readonly ApexCharts.ApexChartOptions<CategoryBreakdownItem> categoryBreakdownPieOptions = CreateCategoryBreakdownPieOptions();

        private IReadOnlyList<ZInAccount> accountOptions = Array.Empty<ZInAccount>();
        private IReadOnlyList<TransactionSummary> summaries = Array.Empty<TransactionSummary>();
        private IReadOnlyList<InsightTransactionRow> transactions = Array.Empty<InsightTransactionRow>();

        private IEnumerable<InsightTransactionRow> AggregateTransactions =>
            transactions.Where(transaction => !transaction.IsMatchedInternalTransfer);
        private IReadOnlyList<InsightTransactionRow> selectedCategoryTransactions = Array.Empty<InsightTransactionRow>();
        private IReadOnlyList<TransactionCategory> transactionCategories = Array.Empty<TransactionCategory>();
        private IReadOnlyList<TransactionCategoryRuleOptions> categoryRuleOptions = Array.Empty<TransactionCategoryRuleOptions>();
        private List<SaveTransactionCategoryRuleRequest> categoryRules = [];
        private CategoryDetailView categoryDetailView = CategoryDetailView.Transactions;
        private CategoryBreakdownChartView categoryBreakdownChartView = CategoryBreakdownChartView.Pie;

        private IReadOnlyList<InsightMetric> Metrics =>
            new[]
            {
                new InsightMetric("Money in", FormatCurrency(GetSummaryTotal("Money in"))),
                new InsightMetric("Money out", FormatCurrency(GetSummaryTotal("Money out"))),
                new InsightMetric("Net movement", FormatCurrency(GetSummaryTotal("Net movement"))),
                new InsightMetric("Transactions", transactions.Count.ToString("N0"))
            };

        private IEnumerable<SortOption> SortOptions => TransactionSortOptions;

        private string SelectedProviderKey => selectedProvider switch
        {
            InsightProvider.Capitec => FinancialProviders.Capitec.Key,
            InsightProvider.Discovery => FinancialProviders.Discovery.Key,
            _ => throw new InvalidOperationException("The selected financial provider is not supported.")
        };

        private TransactionSummary? SelectedSummary =>
            summaries.FirstOrDefault(summary => summary.Name == selectedSummaryName) ?? summaries.FirstOrDefault();

        private string SelectedSummaryName => SelectedSummary?.Name ?? "Summary";

        private string FilterButtonText => filtersExpanded ? "Hide filters" : "Show filters";

        private string SortButtonText => sortExpanded ? "Hide sort" : "Show sort";

        private string ActiveViewTitle => activeView switch
        {
            _ when insightMode == InsightMode.Agent => "Agent insights",
            InsightView.Transactions => $"{transactions.Count:N0} transactions",
            InsightView.Categories => "Categories",
            InsightView.Breakdown => SelectedSummaryName,
            _ => "Built-in insights"
        };

        private string DateRangeLabel => BuildDateRangeLabel(
            activeView == InsightView.Categories ? categoryFromDate : fromDate,
            activeView == InsightView.Categories ? categoryToDate : toDate);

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

        private decimal TransactionMoneyInTotal => AggregateTransactions.Sum(transaction => transaction.MoneyIn ?? 0m);

        private decimal TransactionMoneyOutTotal => AggregateTransactions.Sum(transaction => transaction.MoneyOut ?? 0m);

        private decimal TransactionFeeTotal => AggregateTransactions.Sum(transaction => transaction.Fee ?? 0m);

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

        private IReadOnlyList<CategoryBreakdownItem> SelectedCategoryBreakdownItems
        {
            get
            {
                if (SelectedTransactionCategory == null)
                {
                    return [];
                }

                if (SelectedTransactionCategory.Components.Count == 0)
                {
                    if (selectedCategoryTransactions.Count == 0)
                    {
                        return [];
                    }

                    return SelectedTransactionCategory.Rules
                        .GroupBy(rule => string.IsNullOrWhiteSpace(rule.Name) ? "Untitled" : rule.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                        .Select(group => CreateCategoryBreakdownItem(
                            group.Key,
                            selectedCategoryTransactions.Where(transaction => group.Any(rule => MatchesCategoryRule(rule, transaction)))))
                        .Where(item => item.Amount > 0m || item.TransactionCount > 0)
                        .OrderByDescending(item => item.Amount)
                        .ThenBy(item => item.Name)
                        .ToList();
                }

                return SelectedTransactionCategory.Components
                    .Select(component => transactionCategories.FirstOrDefault(category => category.Id == component.CategoryId))
                    .Where(category => category != null)
                    .Select(category => CreateCategoryBreakdownItem(
                        category!.Name,
                        selectedCategoryTransactions.Where(transaction => MatchesCategory(category, transaction))))
                    .Where(item => item.Amount > 0m || item.TransactionCount > 0)
                    .OrderByDescending(item => item.Amount)
                    .ThenBy(item => item.Name)
                    .ToList();
            }
        }

        private decimal SelectedCategoryBreakdownTotal => SelectedCategoryBreakdownItems.Sum(item => item.Amount);

        private ApexCharts.ApexChartOptions<CategoryBreakdownItem> SelectedCategoryBreakdownPieChartOptions =>
            categoryBreakdownPieOptions;

        private decimal GetSelectedCategoryBreakdownPercent(decimal amount)
        {
            return SelectedCategoryBreakdownTotal <= 0m
                ? 0m
                : Math.Round(amount / SelectedCategoryBreakdownTotal * 100m, 1);
        }

        private static ApexCharts.ApexChartOptions<CategoryBreakdownItem> CreateCategoryBreakdownPieOptions()
        {
            var options = ZakaApexChartOptions.CurrencyPie<CategoryBreakdownItem>(useLegend: false);
            options.DataLabels!.Enabled = true;
            options.DataLabels.Formatter = """
                function(value, options) {
                    const label = options.w.globals.labels[options.seriesIndex];
                    return label + ': ' + Number(value).toFixed(1) + '%';
                }
                """;
            options.PlotOptions!.Pie!.DataLabels!.MinAngleToShowLabel = 1;
            return options;
        }

        private string CategoryDialogTitle => editingCategoryId.HasValue ? "Edit category" : "New category";

        private bool IsAddCategoryRuleDisabled =>
            categoryRuleProviders.Count == 0 ||
            (string.IsNullOrWhiteSpace(categoryRuleCategory) &&
                string.IsNullOrWhiteSpace(categoryRuleDescription)) ||
            (!string.IsNullOrWhiteSpace(categoryRuleDescription) &&
                !categoryRuleDescriptionMatchType.HasValue);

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
            .Where(option => categoryRuleProviders.Contains(option.Provider))
            .SelectMany(option => option.TransactionTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();

        private IReadOnlyList<string> CategoryRuleDescriptionOptions => categoryRuleOptions
            .Where(option => categoryRuleProviders.Contains(option.Provider))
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

        private const int TransactionColumnCount = 8;

        private RenderFragment TransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "110px");
            AddColumn(builder, 1, "160px");
            AddColumn(builder, 2, "35%");
            AddColumn(builder, 3, "16%");
            AddColumn(builder, 4, "130px");
            AddColumn(builder, 5, "130px");
            AddColumn(builder, 6, "110px");
            AddColumn(builder, 7, "140px");
        };

        private RenderFragment CategoryTransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "10%");
            AddColumn(builder, 1, "11%");
            AddColumn(builder, 2, "32%");
            AddColumn(builder, 3, "17%");
            AddColumn(builder, 4, "10%");
            AddColumn(builder, 5, "10%");
            AddColumn(builder, 6, "10%");
        };

        private static readonly IReadOnlyList<SortOption> TransactionSortOptions =
        [
            new(nameof(ZInTransactionSortBy.Date), "Date"),
            new(nameof(ZInTransactionSortBy.Description), "Description"),
            new(nameof(ZInTransactionSortBy.Category), "Category"),
            new(nameof(ZInTransactionSortBy.Amount), "Amount")
        ];

        protected override async Task OnInitializedAsync()
        {
            RestoreFilterState();
            await LoadInsightsAsync();
            await LoadCategorizationAsync();
        }

        private async Task OnProviderChanged(InsightProvider provider)
        {
            selectedProvider = provider;
            selectedAccountNumbers.Clear();
            accountType = null;
            hasLoadedAccounts = false;
            sortBy = nameof(ZInTransactionSortBy.Date);
            selectedGraphType = InsightGraphType.Cashflow;
            classification = null;
            description = null;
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

        private Task OnCategoryFromDateChanged(DateTime? value)
        {
            categoryFromDate = value;
            return Task.CompletedTask;
        }

        private Task OnCategoryToDateChanged(DateTime? value)
        {
            categoryToDate = value;
            return Task.CompletedTask;
        }

        private Task OnClassificationChanged(string? value)
        {
            classification = Clean(value);
            return Task.CompletedTask;
        }

        private Task<IEnumerable<string>> SearchFinancialCategoriesAsync(string? value, CancellationToken ct)
        {
            var options = ClassificationOptions.AsEnumerable();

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
            CaptureFilterState();
        }

        private void ToggleSort()
        {
            sortExpanded = !sortExpanded;
            CaptureFilterState();
        }

        private async Task SetActiveView(InsightView view)
        {
            activeView = view;

            if (activeView == InsightView.Categories)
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
            CaptureFilterState();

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

                await LoadFinancialInsightsAsync();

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

        private async Task LoadFinancialInsightsAsync()
        {
            var filter = new ZInTransactionFilter
            {
                AccountNumbers = Clean(selectedAccountNumbers),
                AccountType = Clean(accountType),
                FromDate = fromDate,
                ToDate = toDate,
                Category = Clean(classification),
                Description = Clean(description),
                Flow = !isCredit.HasValue
                    ? null
                    : isCredit.Value ? ZInTransactionFlow.MoneyIn : ZInTransactionFlow.MoneyOut,
                MinimumAmount = minimumAmount,
                MaximumAmount = maximumAmount,
                Sort = new ZInTransactionSort(ParseFinancialSort(), sortDirection)
            };

            var result = await ZakaInsightsClient
                .PostAsync<ZInTransactionFilter, ZInTransactionQueryResult>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(SelectedProviderKey)}/transactions/query",
                    filter);

            transactions = result.Transactions
                .Select(ToInsightTransactionRow)
                .ToList();
            summaries = result.Summaries;
        }

        private async Task LoadAccountsAsync()
        {
            accountOptions = await ZakaInsightsClient.GetAsync<IReadOnlyList<ZInAccount>>(
                $"api/financial-data/providers/{Uri.EscapeDataString(SelectedProviderKey)}/accounts");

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
            fromDate = CurrentMonthStart;
            toDate = DateTime.Today;
            classification = null;
            description = null;
            isCredit = null;
            minimumAmount = null;
            maximumAmount = null;
            sortDirection = TransactionSortDirection.Descending;
            sortBy = nameof(ZInTransactionSortBy.Date);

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

        private async Task ApplyCategoryFiltersAsync()
        {
            await LoadSelectedCategoryTransactionsAsync();
        }

        private async Task ClearCategoryFiltersAsync()
        {
            categoryFromDate = CurrentMonthStart;
            categoryToDate = DateTime.Today;
            await LoadSelectedCategoryTransactionsAsync();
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

        private IReadOnlyList<ZInAccount> GetDefaultAccounts()
        {
            return accountOptions;
        }

        private void RestoreFilterState()
        {
            var snapshot = FilterState.Snapshot;
            if (snapshot == null)
            {
                return;
            }

            selectedProvider = string.Equals(
                snapshot.ProviderKey,
                FinancialProviders.Discovery.Key,
                StringComparison.OrdinalIgnoreCase)
                    ? InsightProvider.Discovery
                    : InsightProvider.Capitec;
            selectedAccountNumbers = snapshot.AccountNumbers
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            accountType = snapshot.AccountType;
            fromDate = snapshot.FromDate;
            toDate = snapshot.ToDate;
            classification = snapshot.Category;
            description = snapshot.Description;
            isCredit = snapshot.IsCredit;
            minimumAmount = snapshot.MinimumAmount;
            maximumAmount = snapshot.MaximumAmount;
            sortBy = snapshot.SortBy;
            sortDirection = snapshot.SortDirection;
            filtersExpanded = snapshot.FiltersExpanded;
            sortExpanded = snapshot.SortExpanded;
            categoryFromDate = snapshot.CategoryFromDate;
            categoryToDate = snapshot.CategoryToDate;
        }

        private void CaptureFilterState()
        {
            FilterState.Snapshot = new InsightsFilterSnapshot(
                SelectedProviderKey,
                selectedAccountNumbers.OrderBy(value => value).ToList(),
                accountType,
                fromDate,
                toDate,
                classification,
                description,
                isCredit,
                minimumAmount,
                maximumAmount,
                sortBy,
                sortDirection,
                filtersExpanded,
                sortExpanded,
                categoryFromDate,
                categoryToDate);
        }

        private ZInTransactionSortBy ParseFinancialSort()
        {
            return Enum.TryParse<ZInTransactionSortBy>(sortBy, out var parsed)
                ? parsed
                : ZInTransactionSortBy.Date;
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
            activeView == InsightView.Categories
                ? "insight-panel insights-workspace-panel category-workspace-panel"
                : "insight-panel insights-workspace-panel";

        private string GetDailySpendGraphButtonClass(DailySpendGraphView view)
        {
            return dailySpendGraphView == view ? "active-view-button" : string.Empty;
        }

        private string GetCategoryCardClass(TransactionCategory category)
        {
            return SelectedTransactionCategory?.Id == category.Id ? "selected" : string.Empty;
        }

        private async Task SelectTransactionCategory(int categoryId)
        {
            selectedCategoryId = categoryId;
            categoryDetailView = CategoryDetailView.Transactions;
            await LoadSelectedCategoryTransactionsAsync();
        }

        private void SetCategoryDetailView(CategoryDetailView view)
        {
            categoryDetailView = view;
        }

        private void SetCategoryBreakdownChartView(CategoryBreakdownChartView view)
        {
            categoryBreakdownChartView = view;
        }

        private string GetCategoryDetailViewButtonClass(CategoryDetailView view)
        {
            return categoryDetailView == view ? "active-view-button" : string.Empty;
        }

        private static CategoryBreakdownItem CreateCategoryBreakdownItem(
            string name,
            IEnumerable<InsightTransactionRow> source)
        {
            var matchingTransactions = source.ToList();
            return new CategoryBreakdownItem(
                name,
                matchingTransactions.Sum(GetCategoryTransactionAmount),
                matchingTransactions.Count);
        }

        private static decimal GetCategoryTransactionAmount(InsightTransactionRow transaction)
        {
            if (transaction.IsMatchedInternalTransfer)
            {
                return 0m;
            }

            return (transaction.MoneyIn ?? 0m) +
                (transaction.MoneyOut ?? 0m) +
                (transaction.Fee ?? 0m);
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

            var match = $"{rule.Provider} + {string.Join(" + ", parts)}";
            return string.IsNullOrWhiteSpace(rule.Name) ? match : $"{rule.Name}: {match}";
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
                    rule.DescriptionMatchType,
                    rule.Name))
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

                TransactionCategory savedCategory;
                if (editingCategoryId.HasValue)
                {
                    savedCategory = await ZakaInsightsClient.PutAsync<SaveTransactionCategoryRequest, TransactionCategory>(
                        $"api/transaction-categories/{editingCategoryId.Value}",
                        request);
                }
                else
                {
                    savedCategory = await ZakaInsightsClient.PostAsync<SaveTransactionCategoryRequest, TransactionCategory>(
                        "api/transaction-categories",
                        request);
                }

                isCategoryDialogOpen = false;
                selectedCategoryId = savedCategory.Id;
                await LoadCategorizationAsync();
                await LoadSelectedCategoryTransactionsAsync();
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

            var rules = categoryRuleProviders
                .OrderBy(provider => provider)
                .Select(provider => new SaveTransactionCategoryRuleRequest(
                    provider,
                    Clean(categoryRuleCategory),
                    Clean(categoryRuleDescription),
                    string.IsNullOrWhiteSpace(categoryRuleDescription)
                        ? null
                        : categoryRuleDescriptionMatchType,
                    Clean(categoryRuleName)))
                .ToList();

            if (editingCategoryRuleIndex is { } ruleIndex && ruleIndex >= 0 && ruleIndex < categoryRules.Count)
            {
                categoryRules[ruleIndex] = rules[0];
                categoryRules.InsertRange(ruleIndex + 1, rules.Skip(1));
            }
            else
            {
                categoryRules.AddRange(rules);
            }

            ClearCategoryRuleForm();
        }

        private void EditCategoryRule(int ruleIndex)
        {
            if (ruleIndex < 0 || ruleIndex >= categoryRules.Count)
            {
                return;
            }

            var rule = categoryRules[ruleIndex];
            editingCategoryRuleIndex = ruleIndex;
            categoryRuleProviders = new HashSet<string>([rule.Provider], StringComparer.OrdinalIgnoreCase);
            categoryRuleCategory = rule.Category;
            categoryRuleDescription = rule.DescriptionValue;
            categoryRuleDescriptionMatchType = rule.DescriptionMatchType;
            categoryRuleName = rule.Name;
            categoryRuleCategorySearch = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleCategoryDropdownOpen = false;
            isCategoryRuleDescriptionDropdownOpen = false;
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

        private void RemoveCategoryRule(int ruleIndex)
        {
            if (ruleIndex < 0 || ruleIndex >= categoryRules.Count)
            {
                return;
            }

            categoryRules.RemoveAt(ruleIndex);
            ClearCategoryRuleForm();
        }

        private void OnCategoryRuleProvidersChanged(IEnumerable<string> values)
        {
            categoryRuleProviders = values
                .Select(Clean)
                .Where(value => value != null)
                .Select(value => value!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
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
            if (categoryRuleProviders.Count == 0)
            {
                return;
            }

            isCategoryRuleCategoryDropdownOpen = !isCategoryRuleCategoryDropdownOpen;
            isCategoryRuleDescriptionDropdownOpen = false;
        }

        private void ToggleCategoryRuleDescriptionDropdown()
        {
            if (categoryRuleProviders.Count == 0)
            {
                return;
            }

            isCategoryRuleDescriptionDropdownOpen = !isCategoryRuleDescriptionDropdownOpen;
            isCategoryRuleCategoryDropdownOpen = false;
        }

        private void OnCategoryRuleDescriptionMatchTypeChanged(DescriptionMatchType? value)
        {
            categoryRuleDescriptionMatchType = value;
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
            editingCategoryRuleIndex = null;
            categoryRuleProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            categoryRuleCategory = null;
            categoryRuleDescription = null;
            categoryRuleDescriptionMatchType = null;
            categoryRuleName = null;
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
            CaptureFilterState();

            try
            {
                if (SelectedTransactionCategory == null)
                {
                    selectedCategoryTransactions = [];
                    return;
                }

                var categoryTransactions = new List<InsightTransactionRow>();
                var effectiveRules = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategoryRule>>(
                        $"api/transaction-categories/{SelectedTransactionCategory.Id}/effective-rules");

                foreach (var provider in effectiveRules
                    .Select(rule => rule.Provider)
                    .Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var filter = new ZInTransactionFilter
                    {
                        FromDate = categoryFromDate,
                        ToDate = categoryToDate,
                        Sort = new ZInTransactionSort(
                            ZInTransactionSortBy.Date,
                            TransactionSortDirection.Descending)
                    };

                    var result = await ZakaInsightsClient
                        .PostAsync<ZInTransactionFilter, ZInTransactionQueryResult>(
                            $"api/financial-data/providers/{Uri.EscapeDataString(GetProviderKey(provider))}/transactions/query",
                            filter);

                    categoryTransactions.AddRange(result.Transactions
                        .Select(ToInsightTransactionRow)
                        .Where(transaction => MatchesCategoryRules(effectiveRules, transaction)));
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

        private static bool MatchesCategoryRules(
            IReadOnlyList<TransactionCategoryRule> rules,
            InsightTransactionRow transaction)
        {
            var providerRules = rules
                .Where(rule => string.Equals(rule.Provider, transaction.Provider, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (providerRules.Count == 0)
            {
                return false;
            }

            var exclusions = providerRules
                .Where(rule => rule.DescriptionMatchType == DescriptionMatchType.NotContains)
                .ToList();

            if (exclusions.Any(rule => CategoryMatches(rule, transaction) &&
                !string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                transaction.Description.Contains(rule.DescriptionValue.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            var inclusions = providerRules
                .Where(rule => rule.DescriptionMatchType != DescriptionMatchType.NotContains)
                .ToList();

            return inclusions.Count > 0
                ? inclusions.Any(rule => MatchesCategoryRule(rule, transaction))
                : exclusions.Any(rule => MatchesCategoryRule(rule, transaction));
        }

        private static bool CategoryMatches(
            TransactionCategoryRule rule,
            InsightTransactionRow transaction)
        {
            return string.IsNullOrWhiteSpace(rule.Category) ||
                string.Equals(rule.Category, transaction.Category, StringComparison.OrdinalIgnoreCase);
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

        private static string FormatDescriptionMatchType(DescriptionMatchType? matchType)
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
            var monthlyValues = AggregateTransactions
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
            var metricTransactions = selectedGraphType == InsightGraphType.TransactionVolume
                ? transactions
                : AggregateTransactions;
            var monthlyValues = metricTransactions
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
            var dailyValues = AggregateTransactions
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
            var monthlyValues = AggregateTransactions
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

        private string BuildDateRangeLabel(DateTime? selectedFromDate, DateTime? selectedToDate)
        {
            var rangeTransactions = activeView == InsightView.Categories
                ? selectedCategoryTransactions
                : transactions;

            DateTime? inferredFromDate = rangeTransactions.Count == 0
                ? null
                : rangeTransactions.Min(transaction => transaction.Date).Date;
            DateTime? inferredToDate = rangeTransactions.Count == 0
                ? null
                : rangeTransactions.Max(transaction => transaction.Date).Date;

            var effectiveFromDate = selectedFromDate?.Date ?? inferredFromDate;
            var effectiveToDate = selectedToDate?.Date ?? inferredToDate;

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

        private static string FormatSelectedRuleProviders(IReadOnlyList<string> providers)
        {
            return providers.Count switch
            {
                0 => "Select banks",
                1 => providers[0],
                _ => $"{providers.Count} banks"
            };
        }

        private static string GetProviderKey(string provider)
        {
            return FinancialProviders.Resolve(provider)?.Key ?? provider.Trim().ToLowerInvariant();
        }

        private static InsightTransactionRow ToInsightTransactionRow(ZInTransaction transaction)
        {
            var provider = FinancialProviders.Resolve(transaction.Provider)?.Name ?? transaction.Provider;

            return new InsightTransactionRow(
                provider,
                transaction.AccountNumber,
                transaction.Date,
                transaction.Description,
                transaction.Category,
                transaction.ImportSource ?? string.Empty,
                transaction.MoneyIn,
                transaction.MoneyOut,
                transaction.Fee,
                transaction.Balance,
                transaction.IsMatchedInternalTransfer);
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
            Categories,
            Breakdown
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

        private enum CategoryDetailView
        {
            Transactions,
            Breakdown
        }

        private enum CategoryBreakdownChartView
        {
            Pie,
            Bar
        }

        private sealed record SortOption(string Value, string Label);

        private sealed record InsightMetric(string Label, string Value);

        private sealed record CategoryBreakdownItem(string Name, decimal Amount, int TransactionCount);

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
            public decimal MoneyInTotal => Transactions
                .Where(transaction => !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.MoneyIn ?? 0m);

            public decimal MoneyOutTotal => Transactions
                .Where(transaction => !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.MoneyOut ?? 0m);

            public decimal FeeTotal => Transactions
                .Where(transaction => !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.Fee ?? 0m);
        }

        private sealed record InsightTransactionRow(
            string Provider,
            string AccountNumber,
            DateTime Date,
            string Description,
            string Category,
            string ImportSource,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee,
            decimal? Balance,
            bool IsMatchedInternalTransfer);
    }
}
