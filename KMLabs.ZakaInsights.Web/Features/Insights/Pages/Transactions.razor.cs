using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Rules;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Insights.Services;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using System.Globalization;

namespace KMLabs.ZakaInsights.Web.Features.Insights.Pages
{
    public partial class Transactions
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IInsightsFilterState FilterState { get; set; } = default!;

        [Parameter]
        [SupplyParameterFromQuery(Name = "view")]
        public string? InitialView { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "categoryId")]
        public int? InitialCategoryId { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "provider")]
        public string? InitialProvider { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "account")]
        public string? InitialAccountNumber { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "from")]
        public string? InitialFromDate { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "to")]
        public string? InitialToDate { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "refs")]
        public string? InitialTransactionReferences { get; set; }

        private HashSet<string> selectedProviderKeys = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> selectedAccountKeys = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> transactionReferenceKeys = new(StringComparer.OrdinalIgnoreCase);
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
        private string transactionDateRangeKey = CurrentMonthKey;
        private string categoryDateRangeKey = CurrentMonthKey;
        private string sortBy = nameof(ZInTransactionSortBy.Date);
        private TransactionSortDirection sortDirection = TransactionSortDirection.Descending;
        private string? selectedSummaryName;
        private string? errorMessage;
        private bool isLoading;
        private bool hasLoadedAccounts;
        private bool filtersExpanded;
        private bool isCategoryDialogOpen;
        private bool isCategoryRuleDialogOpen;
        private bool isDeleteCategoryDialogOpen;
        private bool isCategoryRuleCategoryDropdownOpen;
        private bool isCategoryRuleDescriptionDropdownOpen;
        private bool showCategoryRules = true;
        private InsightMode insightMode = InsightMode.BuiltIn;
        private InsightView activeView = InsightView.Transactions;
        private InsightGraphType selectedGraphType = InsightGraphType.Cashflow;
        private DailySpendGraphView dailySpendGraphView = DailySpendGraphView.Bar;
        private string? agentInstruction;
        private int? selectedCategoryId;
        private string? categoryListSearch;
        private int? editingCategoryId;
        private int? categoryParentId;
        private int? editingCategoryRuleIndex;
        private string? categoryName;
        private string categoryIcon = DefaultCategoryIconKey;
        private string? categoryIconSearch;
        private HashSet<string> categoryRuleProviders = new(StringComparer.OrdinalIgnoreCase);
        private string? categoryRuleCategory;
        private string? categoryRuleDescription;
        private string? categoryRuleName;
        private DescriptionMatchType? categoryRuleDescriptionMatchType;
        private string? categoryRuleCategorySearch;
        private string? categoryRuleDescriptionSearch;
        private string? categoryActionErrorMessage;
        private bool isSavingCategory;
        private TransactionCategory? categoryPendingDeletion;
        private List<int> componentCategoryIds = [];
        private List<int> excludedComponentCategoryIds = [];
        private List<int> categoryNavigationBackIds = [];
        private List<int> categoryNavigationForwardIds = [];

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private const string CustomDateRangeKey = "custom";
        private const string DefaultCategoryIconKey = "category";
        private static DateTime CurrentMonthStart => new(DateTime.Today.Year, DateTime.Today.Month, 1);
        private static string CurrentMonthKey => FormatMonthKey(CurrentMonthStart);
        private bool HasInvalidAmountRange =>
            minimumAmount.HasValue &&
            maximumAmount.HasValue &&
            minimumAmount.Value > maximumAmount.Value;
        private static readonly IReadOnlyList<CategoryIconOption> CategoryIconOptions =
        [
            new("category", "General", Icons.Material.Rounded.Category),
            new("shopping", "Shopping", Icons.Material.Rounded.ShoppingBag),
            new("groceries", "Groceries", Icons.Material.Rounded.LocalGroceryStore),
            new("restaurant", "Food", Icons.Material.Rounded.Restaurant),
            new("fast-food", "Takeaways", Icons.Material.Rounded.Fastfood),
            new("coffee", "Coffee", Icons.Material.Rounded.LocalCafe),
            new("transport", "Transport", Icons.Material.Rounded.DirectionsCar),
            new("bus", "Bus", Icons.Material.Rounded.DirectionsBus),
            new("train", "Train", Icons.Material.Rounded.Train),
            new("flight", "Travel", Icons.Material.Rounded.Flight),
            new("fuel", "Fuel", Icons.Material.Rounded.LocalGasStation),
            new("home", "Home", Icons.Material.Rounded.Home),
            new("rent", "Rent", Icons.Material.Rounded.House),
            new("utilities", "Utilities", Icons.Material.Rounded.Bolt),
            new("electricity", "Electricity", Icons.Material.Rounded.ElectricalServices),
            new("water", "Water", Icons.Material.Rounded.WaterDrop),
            new("wifi", "Internet", Icons.Material.Rounded.Wifi),
            new("receipt", "Bills", Icons.Material.Rounded.ReceiptLong),
            new("payments", "Payments", Icons.Material.Rounded.Payments),
            new("bank", "Banking", Icons.Material.Rounded.AccountBalance),
            new("card", "Card", Icons.Material.Rounded.CreditCard),
            new("cash", "Cash", Icons.Material.Rounded.Paid),
            new("savings", "Savings", Icons.Material.Rounded.Savings),
            new("phone", "Phone", Icons.Material.Rounded.PhoneIphone),
            new("work", "Work", Icons.Material.Rounded.Work),
            new("school", "Education", Icons.Material.Rounded.School),
            new("health", "Health", Icons.Material.Rounded.MedicalServices),
            new("fitness", "Fitness", Icons.Material.Rounded.FitnessCenter),
            new("family", "Family", Icons.Material.Rounded.FamilyRestroom),
            new("childcare", "Child care", Icons.Material.Rounded.ChildCare),
            new("clothes", "Clothes", Icons.Material.Rounded.Checkroom),
            new("personal-care", "Personal care", Icons.Material.Rounded.Spa),
            new("hair", "Hair", Icons.Material.Rounded.ContentCut),
            new("gifts", "Gifts", Icons.Material.Rounded.CardGiftcard),
            new("entertainment", "Entertainment", Icons.Material.Rounded.Movie),
            new("music", "Music", Icons.Material.Rounded.MusicNote),
            new("games", "Games", Icons.Material.Rounded.SportsEsports),
            new("repairs", "Repairs", Icons.Material.Rounded.Handyman),
            new("insurance", "Insurance", Icons.Material.Rounded.Shield),
            new("heart", "Support", Icons.Material.Rounded.Favorite),
            new("income", "Income", Icons.Material.Rounded.TrendingUp),
            new("debt", "Debt", Icons.Material.Rounded.RequestQuote),
            new("tax", "Tax", Icons.Material.Rounded.Assignment),
            new("wallet", "Wallet", Icons.Material.Rounded.Wallet),
            new("atm", "ATM", Icons.Material.Rounded.LocalAtm),
            new("store", "Store", Icons.Material.Rounded.Storefront),
            new("subscriptions", "Subscriptions", Icons.Material.Rounded.Subscriptions),
            new("cloud", "Cloud", Icons.Material.Rounded.Cloud),
            new("laptop", "Technology", Icons.Material.Rounded.LaptopMac),
            new("pets", "Pets", Icons.Material.Rounded.Pets),
            new("travel-stay", "Stay", Icons.Material.Rounded.Hotel),
            new("holiday", "Holiday", Icons.Material.Rounded.BeachAccess),
            new("parking", "Parking", Icons.Material.Rounded.LocalParking),
            new("cleaning", "Cleaning", Icons.Material.Rounded.CleaningServices),
            new("charity", "Giving", Icons.Material.Rounded.VolunteerActivism)
        ];

        private readonly ApexCharts.ApexChartOptions<CashflowPoint> cashflowChartOptions = ZakaApexChartOptions.Currency<CashflowPoint>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> categoryChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> topCategoriesChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<TransactionSummaryItem> breakdownChartOptions = ZakaApexChartOptions.Currency<TransactionSummaryItem>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> dailySpendChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<MonthlyMetricPoint> averageTransactionChartOptions = ZakaApexChartOptions.Currency<MonthlyMetricPoint>();
        private readonly ApexCharts.ApexChartOptions<BalancePoint> balanceChartOptions = ZakaApexChartOptions.Currency<BalancePoint>();
        private readonly ApexCharts.ApexChartOptions<CategoryBreakdownItem> categoryBreakdownChartOptions = ZakaApexChartOptions.Currency<CategoryBreakdownItem>();
        private readonly ApexCharts.ApexChartOptions<CategoryBreakdownItem> categoryBreakdownPieOptions = CreateCategoryBreakdownPieOptions();

        private IReadOnlyList<ZInAccount> availableAccountOptions = Array.Empty<ZInAccount>();
        private IReadOnlyList<ZInAccount> accountOptions = Array.Empty<ZInAccount>();
        private IReadOnlyList<string> ProviderOptions => availableAccountOptions
            .Select(account => account.Provider)
            .Where(provider => !string.IsNullOrWhiteSpace(provider))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(FormatProviderName)
            .ToList();
        private IReadOnlyList<string> ProviderRuleOptions => ProviderOptions
            .Select(FormatProviderName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        private IReadOnlyList<TransactionSummary> summaries = Array.Empty<TransactionSummary>();
        private IReadOnlyList<InsightTransactionRow> transactions = Array.Empty<InsightTransactionRow>();

        private IEnumerable<InsightTransactionRow> AggregateTransactions =>
            transactions.Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer);
        private IEnumerable<InsightTransactionRow> AggregateFeeTransactions
        {
            get
            {
                var matchedSplitParentIds = transactions
                    .Where(transaction =>
                        transaction.IsMatchedInternalTransfer &&
                        transaction.ParentTransactionId.HasValue)
                    .Select(transaction => transaction.ParentTransactionId!.Value)
                    .ToHashSet();

                return transactions.Where(transaction =>
                    !transaction.ParentTransactionId.HasValue &&
                    !transaction.IsMatchedInternalTransfer &&
                    !matchedSplitParentIds.Contains(transaction.Id));
            }
        }
        private IReadOnlyList<InsightTransactionRow> selectedCategoryTransactions = Array.Empty<InsightTransactionRow>();
        private InsightTransactionRow? editingDescriptionTransaction;
        private string editingDescriptionValue = string.Empty;
        private bool applyDescriptionOverrideToMatchingTransactions;
        private InsightTransactionRow? editingTransactionNameTransaction;
        private string editingTransactionNameValue = string.Empty;
        private bool applyTransactionNameToMatchingTransactions;
        private bool applyTransactionNameToFutureTransactions;
        private bool isSavingTransactionName;
        private InsightTransactionRow? revertingDescriptionTransaction;
        private bool applyDescriptionRevertToMatchingTransactions;
        private bool isSavingTransactionDescription;
        private InsightTransactionRow? splittingTransaction;
        private List<TransactionSplitChildEditor> splitChildren = [];
        private bool isSavingTransactionSplit;
        private string? transactionSplitErrorMessage;
        private string? editingTransactionCategoryKey;
        private InsightTransactionRow? editingTransactionCategoryTransaction;
        private string editingTransactionCategoryValue = string.Empty;
        private bool isTransactionCategoryDropdownOpen;
        private string? transactionCategorySearch;
        private bool applyCategoryOverrideToMatchingTransactions;
        private bool applyCategoryOverrideToFutureTransactions;
        private InsightTransactionRow? revertingCategoryTransaction;
        private bool applyCategoryRevertToMatchingTransactions;
        private bool isProviderCategoryDialogOpen;
        private string providerCategoryDialogName = string.Empty;
        private string? providerCategoryDialogErrorMessage;
        private bool isSavingProviderCategory;
        private bool isDeletingProviderCategory;
        private string? customTransactionCategorySearch;
        private IReadOnlyList<CustomTransactionCategory> customTransactionCategories = Array.Empty<CustomTransactionCategory>();
        private CustomTransactionCategory? editingProviderCategory;
        private CustomTransactionCategory? deletingProviderCategory;
        private bool isSavingTransactionCategory;
        private InsightTransactionRow? overrideHistoryTransaction;
        private IReadOnlyList<ZInTransactionOverrideHistoryEntry> overrideHistory = Array.Empty<ZInTransactionOverrideHistoryEntry>();
        private bool isLoadingOverrideHistory;
        private string? overrideHistoryErrorMessage;
        private IReadOnlyList<ZInTransactionOverrideRule> transactionOverrideRules = Array.Empty<ZInTransactionOverrideRule>();
        private ZInTransactionOverrideRule? overrideRulePendingCancellation;
        private bool isLoadingOverrideRules;
        private bool isCancelOverrideRuleDialogOpen;
        private bool isCancellingOverrideRule;
        private string? overrideRulesErrorMessage;
        private string? overrideRuleSearch;
        private OverrideRuleSortColumn? overrideRuleSortColumn;
        private TransactionSortDirection overrideRuleSortDirection = TransactionSortDirection.Ascending;
        private IReadOnlyList<ZInTransactionNameRule> transactionNameRules = Array.Empty<ZInTransactionNameRule>();
        private ZInTransactionNameRule? editingTransactionNameRule;
        private ZInTransactionNameRule? transactionNameRulePendingDeletion;
        private bool isLoadingTransactionNameRules;
        private bool isSavingTransactionNameRule;
        private bool isDeletingTransactionNameRule;
        private string? transactionNameRulesErrorMessage;
        private string? transactionNameRuleSearch;
        private IReadOnlyList<ZInTransferRule> transferRules = Array.Empty<ZInTransferRule>();
        private IReadOnlyList<ZInSystemTransferRule> systemTransferRules = Array.Empty<ZInSystemTransferRule>();
        private IReadOnlyList<ZInAccount> transferAccountOptions = Array.Empty<ZInAccount>();
        private IReadOnlyList<ZInTransaction> sourceTransferTransactions = Array.Empty<ZInTransaction>();
        private IReadOnlyList<ZInTransaction> destinationTransferTransactions = Array.Empty<ZInTransaction>();
        private TransferWorkspaceView transferWorkspaceView = TransferWorkspaceView.System;
        private ZInTransferRule? editingTransferRule;
        private ZInTransferRule? transferRulePendingDeletion;
        private bool isTransferRuleDialogOpen;
        private int transferRuleDialogStep = 1;
        private string transferRuleName = string.Empty;
        private TransferRuleType transferRuleType = TransferRuleType.InterAccount;
        private string? sourceTransferAccountKey;
        private string? destinationTransferAccountKey;
        private int? sourceTransferTransactionId;
        private int? destinationTransferTransactionId;
        private string? sourceTransferTransactionSearch;
        private string? destinationTransferTransactionSearch;
        private bool applyTransferRuleToExistingTransactions = true;
        private bool applyTransferRuleToFutureTransactions = true;
        private bool isLoadingTransferRules;
        private bool isLoadingTransferTransactions;
        private bool isSavingTransferRule;
        private bool isDeletingTransferRule;
        private string? transferRulesErrorMessage;
        private IReadOnlyList<TransactionCategory> transactionCategories = Array.Empty<TransactionCategory>();
        private IReadOnlyList<TransactionCategoryRuleOptions> categoryRuleOptions = Array.Empty<TransactionCategoryRuleOptions>();
        private List<SaveTransactionCategoryRuleRequest> categoryRules = [];
        private CategoryDetailView categoryDetailView = CategoryDetailView.Transactions;
        private CategoryBreakdownChartView categoryBreakdownChartView = CategoryBreakdownChartView.Pie;
        private CategoryWorkspaceView categoryWorkspaceView = CategoryWorkspaceView.DerivedCategories;

        private IReadOnlyList<CustomTransactionCategory> FilteredCustomTransactionCategories =>
            customTransactionCategories
                .Where(category =>
                    string.IsNullOrWhiteSpace(customTransactionCategorySearch) ||
                    category.Name.Contains(customTransactionCategorySearch.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

        private IReadOnlyList<ZInTransactionOverrideRule> FilteredTransactionOverrideRules
        {
            get
            {
                IEnumerable<ZInTransactionOverrideRule> rules = transactionOverrideRules;
                var search = Clean(overrideRuleSearch);
                if (search != null)
                {
                    rules = rules.Where(rule =>
                        FormatProviderName(rule.Provider).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        rule.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        rule.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        rule.OverrideCategory.Contains(search, StringComparison.OrdinalIgnoreCase));
                }

                if (!overrideRuleSortColumn.HasValue)
                {
                    return rules.ToList();
                }

                rules = (overrideRuleSortColumn.Value, overrideRuleSortDirection) switch
                {
                    (OverrideRuleSortColumn.Provider, TransactionSortDirection.Ascending) =>
                        rules.OrderBy(rule => FormatProviderName(rule.Provider), StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Provider, TransactionSortDirection.Descending) =>
                        rules.OrderByDescending(rule => FormatProviderName(rule.Provider), StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Description, TransactionSortDirection.Ascending) =>
                        rules.OrderBy(rule => rule.Description, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Description, TransactionSortDirection.Descending) =>
                        rules.OrderByDescending(rule => rule.Description, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Category, TransactionSortDirection.Ascending) =>
                        rules.OrderBy(rule => rule.Category, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Category, TransactionSortDirection.Descending) =>
                        rules.OrderByDescending(rule => rule.Category, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.OverrideCategory, TransactionSortDirection.Ascending) =>
                        rules.OrderBy(rule => rule.OverrideCategory, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.OverrideCategory, TransactionSortDirection.Descending) =>
                        rules.OrderByDescending(rule => rule.OverrideCategory, StringComparer.OrdinalIgnoreCase),
                    (OverrideRuleSortColumn.Created, TransactionSortDirection.Ascending) =>
                        rules.OrderBy(rule => rule.CreatedAtUtc),
                    (OverrideRuleSortColumn.Created, TransactionSortDirection.Descending) =>
                        rules.OrderByDescending(rule => rule.CreatedAtUtc),
                    _ => rules
                };

                return rules.ToList();
            }
        }

        private IReadOnlyList<ZInTransactionNameRule> FilteredTransactionNameRules =>
            transactionNameRules
                .Where(rule =>
                    string.IsNullOrWhiteSpace(transactionNameRuleSearch) ||
                    rule.Name.Contains(transactionNameRuleSearch.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

        private IReadOnlyList<ZInTransaction> FilteredSourceTransferTransactions =>
            FilterTransferTransactions(sourceTransferTransactions, sourceTransferTransactionSearch);

        private IReadOnlyList<ZInTransaction> FilteredDestinationTransferTransactions =>
            FilterTransferTransactions(destinationTransferTransactions, destinationTransferTransactionSearch);

        private string OverrideRuleSortIcon =>
            overrideRuleSortDirection == TransactionSortDirection.Ascending
                ? Icons.Material.Rounded.ArrowUpward
                : Icons.Material.Rounded.ArrowDownward;

        private IReadOnlyList<InsightMetric> Metrics =>
            new[]
            {
                new InsightMetric("Money in", FormatCurrency(GetSummaryTotal("Money in"))),
                new InsightMetric("Money out", FormatCurrency(GetSummaryTotal("Money out"))),
                new InsightMetric("Net movement", FormatCurrency(GetSummaryTotal("Net movement"))),
                new InsightMetric("Transactions", transactions.Count.ToString("N0"))
            };

        private bool IsMultipleProvidersSelected => selectedProviderKeys.Count > 1;

        private bool ShowBalanceColumn => selectedAccountKeys.Count == 1;

        private int TransactionColumnCount => (IsMultipleProvidersSelected ? 9 : 8) + (ShowBalanceColumn ? 1 : 0);

        private TransactionSummary? SelectedSummary =>
            summaries.FirstOrDefault(summary => summary.Name == selectedSummaryName) ?? summaries.FirstOrDefault();

        private string SelectedSummaryName => SelectedSummary?.Name ?? "Summary";

        private string FilterButtonText => filtersExpanded ? "Hide filters" : "Show filters";

        private bool IsTransactionSortActive(ZInTransactionSortBy column) =>
            string.Equals(sortBy, column.ToString(), StringComparison.OrdinalIgnoreCase);

        private string TransactionSortIcon => sortDirection == TransactionSortDirection.Ascending
            ? Icons.Material.Rounded.ArrowUpward
            : Icons.Material.Rounded.ArrowDownward;

        private string ActiveViewTitle => activeView switch
        {
            InsightView.Transactions => $"{transactions.Count:N0} transactions",
            InsightView.Categories => "Categories",
            InsightView.Overrides => $"{transactionOverrideRules.Count:N0} future overrides",
            InsightView.NamedTransactions => $"{transactionNameRules.Count:N0} transaction names",
            InsightView.Transfers => "Transfer matching",
            _ => $"{transactions.Count:N0} transactions"
        };

        private string DateRangeLabel =>
            activeView is InsightView.Overrides or InsightView.NamedTransactions or InsightView.Transfers ||
            (activeView == InsightView.Categories &&
             categoryWorkspaceView == CategoryWorkspaceView.TransactionCategories)
                ? string.Empty
                : BuildDateRangeLabel(
                    activeView == InsightView.Categories ? categoryFromDate : fromDate,
                    activeView == InsightView.Categories ? categoryToDate : toDate);

        private bool IsTransactionCustomDateRange => transactionDateRangeKey == CustomDateRangeKey;

        private bool IsCategoryCustomDateRange => categoryDateRangeKey == CustomDateRangeKey;

        private IReadOnlyList<MonthFilterOption> TransactionMonthFilterOptions =>
            BuildMonthFilterOptions(fromDate, toDate);

        private IReadOnlyList<MonthFilterOption> CategoryMonthFilterOptions =>
            BuildMonthFilterOptions(categoryFromDate, categoryToDate);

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

        private decimal TransactionFeeTotal => AggregateFeeTransactions.Sum(transaction => transaction.Fee ?? 0m);

        private decimal? TransactionBalanceTotal => transactions
            .Where(transaction => transaction.Balance.HasValue)
            .OrderByDescending(transaction => transaction.Date)
            .FirstOrDefault()
            ?.Balance;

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

        private TransactionCategory? SelectedTransactionCategory => Clean(categoryListSearch) == null
            ? transactionCategories.FirstOrDefault(category => category.Id == selectedCategoryId) ??
                VisibleTransactionCategories.FirstOrDefault()
            : VisibleTransactionCategories.FirstOrDefault(category => category.Id == selectedCategoryId) ??
                VisibleTransactionCategories.FirstOrDefault();

        private IReadOnlyList<TransactionCategory> VisibleTransactionCategories =>
            transactionCategories
                .Where(category => !category.ParentCategoryId.HasValue)
                .Where(MatchesCategoryListSearch)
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

                if (SelectedTransactionCategory.Components.Count == 0 &&
                    SelectedTransactionCategory.Subcategories.Count == 0)
                {
                    if (selectedCategoryTransactions.Count == 0)
                    {
                        return [];
                    }

                    return SelectedTransactionCategory.Rules
                        .GroupBy(rule => string.IsNullOrWhiteSpace(rule.Name) ? "Untitled" : rule.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                        .Select(group => CreateCategoryBreakdownItem(
                            group.Key,
                            selectedCategoryTransactions.Where(transaction => MatchesCategoryRules(group.ToList(), transaction))))
                        .Where(item => item.Amount > 0m || item.TransactionCount > 0)
                        .OrderByDescending(item => item.Amount)
                        .ThenBy(item => item.Name)
                        .ToList();
                }

                var ruleBreakdownItems = SelectedTransactionCategory.Rules
                    .GroupBy(rule => string.IsNullOrWhiteSpace(rule.Name) ? "Custom rules" : rule.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(group => CreateCategoryBreakdownItem(
                        group.Key,
                        selectedCategoryTransactions.Where(transaction => MatchesCategoryRules(group.ToList(), transaction))))
                    .Where(item => item.Amount > 0m || item.TransactionCount > 0);

                var componentBreakdownItems = SelectedTransactionCategory.Components
                    .Where(component => !component.IsExcluded)
                    .Select(component => transactionCategories.FirstOrDefault(category => category.Id == component.CategoryId))
                    .Where(category => category != null)
                    .Select(category => CreateCategoryBreakdownItem(
                        category!.Name,
                        selectedCategoryTransactions.Where(transaction => MatchesCategory(category, transaction))))
                    .Where(item => item.Amount > 0m || item.TransactionCount > 0);

                var subcategoryBreakdownItems = SelectedTransactionCategory.Subcategories
                    .Select(subcategory => transactionCategories.FirstOrDefault(category => category.Id == subcategory.CategoryId))
                    .Where(category => category != null)
                    .Select(category => CreateCategoryBreakdownItem(
                        category!.Name,
                        selectedCategoryTransactions.Where(transaction => MatchesCategory(category, transaction))))
                    .Where(item => item.Amount > 0m || item.TransactionCount > 0);

                return ruleBreakdownItems
                    .Concat(componentBreakdownItems)
                    .Concat(subcategoryBreakdownItems)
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

        private sealed record CategoryIconOption(string Key, string Label, string Icon);

        private bool IsAddCategoryRuleDisabled =>
            categoryRuleProviders.Count == 0 ||
            (string.IsNullOrWhiteSpace(categoryRuleCategory) &&
                string.IsNullOrWhiteSpace(categoryRuleDescription)) ||
            (!string.IsNullOrWhiteSpace(categoryRuleDescription) &&
                !categoryRuleDescriptionMatchType.HasValue);

        private bool IsSaveCategoryDisabled =>
            isSavingCategory ||
            string.IsNullOrWhiteSpace(categoryName) ||
            (categoryRules.Count == 0 && componentCategoryIds.Count == 0);

        private IReadOnlyList<TransactionCategory> ComponentCategoryOptions
        {
            get
            {
                var currentId = editingCategoryId;
                var selectedIds = componentCategoryIds
                    .Concat(excludedComponentCategoryIds)
                    .ToHashSet();

                int? componentParentId = categoryParentId.HasValue
                    ? currentId ?? -1
                    : null;

                return transactionCategories
                    .Where(category => !currentId.HasValue || category.Id != currentId.Value)
                    .Where(category => category.ParentCategoryId == componentParentId)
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

        private IReadOnlyList<TransactionCategory> SelectedExcludedComponentCategories =>
            transactionCategories
                .Where(category => excludedComponentCategoryIds.Contains(category.Id))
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

        private IReadOnlyList<CategoryIconOption> FilteredCategoryIconOptions => FilterIconOptions(
            CategoryIconOptions,
            categoryIconSearch);

        private IReadOnlyList<EditableCategoryRuleRow> CategoryRuleRows => GetCategoryRuleRows(categoryRules);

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

        private RenderFragment TransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, IsMultipleProvidersSelected ? "7%" : "8%");
            var sequence = 1;
            if (IsMultipleProvidersSelected)
            {
                AddColumn(builder, sequence++, "8%");
            }

            AddColumn(builder, sequence++, IsMultipleProvidersSelected
                ? "10%"
                : ShowBalanceColumn ? "13%" : "14%");
            AddColumn(builder, sequence++, IsMultipleProvidersSelected
                ? ShowBalanceColumn ? "28%" : "31%"
                : ShowBalanceColumn ? "29%" : "32%");
            AddColumn(builder, sequence++, IsMultipleProvidersSelected
                ? ShowBalanceColumn ? "15%" : "17%"
                : ShowBalanceColumn ? "14%" : "18%");
            AddColumn(builder, sequence++, "8%");
            AddColumn(builder, sequence++, IsMultipleProvidersSelected
                ? "8%"
                : ShowBalanceColumn ? "8%" : "9%");
            AddColumn(builder, sequence++, IsMultipleProvidersSelected
                ? ShowBalanceColumn ? "5%" : "7%"
                : ShowBalanceColumn ? "6%" : "7%");

            if (ShowBalanceColumn)
            {
                AddColumn(builder, sequence++, IsMultipleProvidersSelected ? "7%" : "10%");
            }

            AddColumn(builder, sequence, "4%");
        };

        private RenderFragment CategoryTransactionColumnGroup => builder =>
        {
            AddColumn(builder, 0, "12%");
            AddColumn(builder, 1, "11%");
            AddColumn(builder, 2, "28%");
            AddColumn(builder, 3, "15%");
            AddColumn(builder, 4, "10%");
            AddColumn(builder, 5, "11%");
            AddColumn(builder, 6, "9%");
            AddColumn(builder, 7, "4%");
        };

        protected override async Task OnInitializedAsync()
        {
            if (string.Equals(InitialView, "categories", StringComparison.OrdinalIgnoreCase))
            {
                activeView = InsightView.Categories;
            }
            else if (string.Equals(InitialView, "overrides", StringComparison.OrdinalIgnoreCase))
            {
                activeView = InsightView.Overrides;
            }
            else if (string.Equals(InitialView, "named-transactions", StringComparison.OrdinalIgnoreCase))
            {
                activeView = InsightView.NamedTransactions;
            }
            else if (string.Equals(InitialView, "transfers", StringComparison.OrdinalIgnoreCase))
            {
                activeView = InsightView.Transfers;
            }
            else
            {
                activeView = InsightView.Transactions;
            }

            if (InitialCategoryId.HasValue)
            {
                selectedCategoryId = InitialCategoryId.Value;
            }

            RestoreFilterState();
            ApplyInitialTransactionQuery();
            await LoadInsightsAsync();
            await LoadCategorizationAsync();

            if (activeView == InsightView.Transfers)
            {
                await LoadTransferWorkspaceAsync();
            }
        }

        private async Task OnProvidersChanged(IEnumerable<string> providers)
        {
            transactionReferenceKeys.Clear();
            selectedProviderKeys = providers
                .Select(Clean)
                .Where(provider => provider != null)
                .Select(provider => provider!)
                .Where(provider => ProviderOptions.Contains(provider, StringComparer.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (selectedProviderKeys.Count == 0)
            {
                selectedProviderKeys.UnionWith(ProviderOptions);
            }

            selectedAccountKeys.Clear();
            accountType = null;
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
            transactionReferenceKeys.Clear();
            SetSelectedAccounts(selectedAccounts);
            await LoadInsightsAsync();
        }

        private async Task OnFromDateChanged(DateTime? value)
        {
            transactionReferenceKeys.Clear();
            fromDate = value;
            transactionDateRangeKey = CustomDateRangeKey;
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnToDateChanged(DateTime? value)
        {
            transactionReferenceKeys.Clear();
            toDate = value;
            transactionDateRangeKey = CustomDateRangeKey;
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnCategoryFromDateChanged(DateTime? value)
        {
            categoryFromDate = value;
            categoryDateRangeKey = CustomDateRangeKey;
            await RefreshCategoryDateRangeAsync();
        }

        private async Task OnCategoryToDateChanged(DateTime? value)
        {
            categoryToDate = value;
            categoryDateRangeKey = CustomDateRangeKey;
            await RefreshCategoryDateRangeAsync();
        }

        private async Task OnTransactionDateRangeChanged(string value)
        {
            transactionReferenceKeys.Clear();
            transactionDateRangeKey = Clean(value) ?? CurrentMonthKey;
            ApplyDateRangeKey(transactionDateRangeKey, (from, to) =>
            {
                fromDate = from;
                toDate = to;
            });

            if (!IsTransactionCustomDateRange)
            {
                await RefreshTransactionFiltersAsync();
            }
        }

        private async Task OnCategoryDateRangeChanged(string value)
        {
            categoryDateRangeKey = Clean(value) ?? CurrentMonthKey;
            ApplyDateRangeKey(categoryDateRangeKey, (from, to) =>
            {
                categoryFromDate = from;
                categoryToDate = to;
            });

            if (!IsCategoryCustomDateRange)
            {
                await LoadSelectedCategoryTransactionsAsync();
            }
        }

        private async Task RefreshCategoryDateRangeAsync()
        {
            if (!categoryFromDate.HasValue ||
                !categoryToDate.HasValue ||
                categoryFromDate.Value.Date > categoryToDate.Value.Date)
            {
                return;
            }

            await LoadSelectedCategoryTransactionsAsync();
        }

        private async Task OnClassificationChanged(string? value)
        {
            transactionReferenceKeys.Clear();
            classification = Clean(value);
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnDescriptionChanged(string? value)
        {
            description = value;
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnFlowChanged(bool? value)
        {
            isCredit = value;
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnMinimumAmountChanged(decimal? value)
        {
            minimumAmount = value;
            await RefreshTransactionFiltersAsync();
        }

        private async Task OnMaximumAmountChanged(decimal? value)
        {
            maximumAmount = value;
            await RefreshTransactionFiltersAsync();
        }

        private async Task RefreshTransactionFiltersAsync()
        {
            transactionReferenceKeys.Clear();

            if (!fromDate.HasValue ||
                !toDate.HasValue ||
                fromDate.Value.Date > toDate.Value.Date ||
                HasInvalidAmountRange)
            {
                CaptureFilterState();
                return;
            }

            await LoadInsightsAsync();
        }

        private Task<IEnumerable<string>> SearchFinancialCategoriesAsync(string? value, CancellationToken ct)
        {
            var options = ClassificationOptions.AsEnumerable();
            var search = Clean(value);

            if (search != null &&
                !string.Equals(search, classification, StringComparison.OrdinalIgnoreCase))
            {
                options = options.Where(option => option.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            return Task.FromResult(options);
        }

        private void ToggleFilters()
        {
            filtersExpanded = !filtersExpanded;
            CaptureFilterState();
        }

        private async Task SetActiveView(InsightView view)
        {
            activeView = view;

            if (activeView == InsightView.Categories)
            {
                await LoadSelectedCategoryTransactionsAsync();
            }
            else if (activeView == InsightView.Overrides)
            {
                await LoadTransactionOverrideRulesAsync();
            }
            else if (activeView == InsightView.NamedTransactions)
            {
                await LoadTransactionNameRulesAsync();
            }
            else if (activeView == InsightView.Transfers)
            {
                await LoadTransferWorkspaceAsync();
            }
        }

        private void ToggleOverrideRuleSort(OverrideRuleSortColumn column)
        {
            if (overrideRuleSortColumn != column)
            {
                overrideRuleSortColumn = column;
                overrideRuleSortDirection = TransactionSortDirection.Ascending;
                return;
            }

            if (overrideRuleSortDirection == TransactionSortDirection.Ascending)
            {
                overrideRuleSortDirection = TransactionSortDirection.Descending;
                return;
            }

            overrideRuleSortColumn = null;
            overrideRuleSortDirection = TransactionSortDirection.Ascending;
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

        private Task SortTransactionsByColumnAsync(ZInTransactionSortBy column)
        {
            if (IsTransactionSortActive(column))
            {
                sortDirection = sortDirection == TransactionSortDirection.Ascending
                    ? TransactionSortDirection.Descending
                    : TransactionSortDirection.Ascending;
            }
            else
            {
                sortBy = column.ToString();
                sortDirection = TransactionSortDirection.Descending;
            }

            transactions = SortTransactionRows(transactions).ToList();
            CaptureFilterState();
            return Task.CompletedTask;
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

                if (!accountOptions.Any() || selectedAccountKeys.Count == 0)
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
            var queries = new List<ZInProviderTransactionQuery>();

            foreach (var providerKey in selectedProviderKeys.OrderBy(provider => provider))
            {
                var providerAccountNumbers = GetSelectedAccountNumbers(providerKey);
                if (providerAccountNumbers.Count == 0)
                {
                    continue;
                }

                var filter = new ZInTransactionFilter
                {
                    AccountNumbers = Clean(providerAccountNumbers),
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

                queries.Add(new ZInProviderTransactionQuery(providerKey, filter));
            }

            var result = await ZakaInsightsClient
                .PostAsync<ZInMultiProviderTransactionQueryRequest, ZInTransactionQueryResult>(
                    "api/financial-data/transactions/query",
                    new ZInMultiProviderTransactionQueryRequest(queries));

            var transactionRows = result.Transactions
                .Select(ToInsightTransactionRow)
                .ToList();

            if (transactionReferenceKeys.Count > 0)
            {
                transactionRows = transactionRows
                    .Where(transaction =>
                        transactionReferenceKeys.Contains(GetTransactionKey(transaction)) ||
                        (transaction.ParentTransactionId.HasValue &&
                            transactionReferenceKeys.Contains(
                                $"{transaction.ProviderKey}:{transaction.ParentTransactionId.Value}")))
                    .ToList();
            }

            transactions = SortTransactionRows(transactionRows).ToList();
            summaries = transactionReferenceKeys.Count > 0
                ? BuildTransactionSummaries(transactions)
                : result.Summaries;
        }

        private IEnumerable<InsightTransactionRow> SortTransactionRows(IEnumerable<InsightTransactionRow> rows)
        {
            var materializedRows = rows.ToList();
            var rootTransactions = materializedRows
                .Where(row => !row.ParentTransactionId.HasValue)
                .ToList();
            var childrenByParent = materializedRows
                .Where(row => row.ParentTransactionId.HasValue)
                .GroupBy(row => $"{row.ProviderKey}:{row.ParentTransactionId!.Value}", StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderBy(row => row.Id).ToList(),
                    StringComparer.OrdinalIgnoreCase);

            var orderedRoots = SortRootTransactionRows(rootTransactions);
            var orderedRows = new List<InsightTransactionRow>(materializedRows.Count);
            foreach (var root in orderedRoots)
            {
                orderedRows.Add(root);
                if (childrenByParent.Remove($"{root.ProviderKey}:{root.Id}", out var children))
                {
                    orderedRows.AddRange(children);
                }
            }

            orderedRows.AddRange(childrenByParent.Values
                .SelectMany(children => children)
                .OrderBy(row => row.Date)
                .ThenBy(row => row.Id));
            return orderedRows;
        }

        private IEnumerable<InsightTransactionRow> SortRootTransactionRows(
            IEnumerable<InsightTransactionRow> rows)
        {
            return ParseFinancialSort() switch
            {
                ZInTransactionSortBy.Description => SortDirection(rows, row => row.Description)
                    .ThenBy(row => row.Date),
                ZInTransactionSortBy.Category => SortDirection(rows, row => row.Category)
                    .ThenByDescending(row => row.Date),
                ZInTransactionSortBy.MoneyIn => SortDirection(rows, row => row.MoneyIn ?? 0m)
                    .ThenByDescending(row => row.Date),
                ZInTransactionSortBy.MoneyOut => SortDirection(rows, row => row.MoneyOut ?? 0m)
                    .ThenByDescending(row => row.Date),
                ZInTransactionSortBy.Fee => SortDirection(rows, row => row.Fee ?? 0m)
                    .ThenByDescending(row => row.Date),
                ZInTransactionSortBy.Amount => SortDirection(rows, row => (row.MoneyIn ?? row.MoneyOut ?? row.Fee) ?? 0m)
                    .ThenByDescending(row => row.Date),
                _ => SortDirection(rows, row => row.Date)
                    .ThenBy(row => row.Provider)
                    .ThenBy(row => row.Description)
            };
        }

        private IOrderedEnumerable<InsightTransactionRow> SortDirection<TKey>(
            IEnumerable<InsightTransactionRow> rows,
            Func<InsightTransactionRow, TKey> keySelector)
        {
            return sortDirection == TransactionSortDirection.Ascending
                ? rows.OrderBy(keySelector)
                : rows.OrderByDescending(keySelector);
        }

        private bool IsEditingTransactionCategory(InsightTransactionRow transaction) =>
            editingTransactionCategoryKey == GetTransactionKey(transaction);

        private IReadOnlyList<string> GetTransactionProviderCategoryOptions(InsightTransactionRow transaction) =>
            categoryRuleOptions
                .Where(option => string.Equals(GetProviderKey(option.Provider), transaction.ProviderKey, StringComparison.OrdinalIgnoreCase))
                .SelectMany(option => option.TransactionTypes)
                .Where(value =>
                    !string.IsNullOrWhiteSpace(value) &&
                    !string.Equals(value, "No category", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value)
                .ToList();

        private IReadOnlyList<string> GetFilteredTransactionProviderCategoryOptions(InsightTransactionRow transaction) =>
            FilterOptions(GetTransactionProviderCategoryOptions(transaction), transactionCategorySearch).ToList();

        private IReadOnlyList<string> GetFilteredTransactionSplitCategoryOptions(
            TransactionSplitChildEditor child) =>
            splittingTransaction == null
                ? []
                : FilterOptions(
                    GetTransactionProviderCategoryOptions(splittingTransaction),
                    child.CategorySearch).ToList();

        private string GetTransactionRowClass(InsightTransactionRow transaction)
        {
            var classes = new List<string>();
            if (transaction.IsSplitParent)
                classes.Add("split-parent-transaction");
            else if (transaction.ParentTransactionId.HasValue)
            {
                classes.Add("split-child-transaction");
                if (!transactions.Any(candidate =>
                        candidate.ParentTransactionId == transaction.ParentTransactionId &&
                        string.Equals(candidate.ProviderKey, transaction.ProviderKey, StringComparison.OrdinalIgnoreCase) &&
                        candidate.Id > transaction.Id))
                {
                    classes.Add("split-last-child-transaction");
                }
            }

            if (transaction.IsMatchedInternalTransfer)
            {
                classes.Add(transaction.IsMatchedCrossBankTransfer
                    ? "matched-cross-bank-transfer"
                    : "matched-internal-transfer");
            }

            return string.Join(' ', classes);
        }

        private static string GetTransactionDescriptionCellClass(InsightTransactionRow transaction)
        {
            var splitClass = transaction.IsSplitParent
                ? "split-parent-transaction-description"
                : transaction.ParentTransactionId.HasValue
                    ? "split-child-transaction-description"
                    : string.Empty;

            return $"transaction-description-cell {splitClass}".TrimEnd();
        }

        private static string? GetTransferMatchRowClass(InsightTransactionRow transaction)
        {
            if (!transaction.IsMatchedInternalTransfer)
                return null;

            return transaction.IsMatchedCrossBankTransfer
                ? "matched-cross-bank-transfer"
                : "matched-internal-transfer";
        }

        private static string? GetTransferMatchTitle(InsightTransactionRow transaction)
        {
            if (transaction.IsSplitParent)
                return "Original bank transaction; its split children are used in calculations.";

            if (transaction.ParentTransactionId.HasValue)
                return "Split child transaction used in calculations.";

            if (!transaction.IsMatchedInternalTransfer)
            {
                return null;
            }

            return transaction.IsMatchedCrossBankTransfer
                ? "Matched cross-bank transfer"
                : "Matched inter-account transfer";
        }

        private void BeginTransactionDescriptionEdit(InsightTransactionRow transaction)
        {
            editingDescriptionTransaction = transaction;
            editingDescriptionValue = transaction.Description;
            applyDescriptionOverrideToMatchingTransactions = false;
            errorMessage = null;
        }

        private void BeginTransactionSplitEdit(InsightTransactionRow transaction)
        {
            var parent = transaction.ParentTransactionId.HasValue
                ? transactions.FirstOrDefault(item =>
                    item.Id == transaction.ParentTransactionId.Value &&
                    string.Equals(item.ProviderKey, transaction.ProviderKey, StringComparison.OrdinalIgnoreCase))
                : transaction;
            if (parent == null || parent.ParentTransactionId.HasValue)
            {
                errorMessage = "The imported parent transaction could not be found in the current view.";
                return;
            }

            splittingTransaction = parent;
            transactionSplitErrorMessage = null;
            splitChildren = transactions
                .Where(item => item.ParentTransactionId == parent.Id &&
                    string.Equals(item.ProviderKey, parent.ProviderKey, StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => item.Id)
                .Select(item => new TransactionSplitChildEditor(item.Description, GetTransactionAmount(item), item.Category))
                .ToList();

            if (splitChildren.Count == 0)
            {
                var amount = GetTransactionAmount(parent);
                if (amount < 0.02m)
                {
                    splittingTransaction = null;
                    errorMessage = "This transaction is too small to split into two positive amounts.";
                    return;
                }

                var firstAmount = decimal.Round(amount / 2m, 2, MidpointRounding.ToZero);
                splitChildren =
                [
                    new TransactionSplitChildEditor(parent.Description, firstAmount, parent.Category),
                    new TransactionSplitChildEditor(parent.Description, amount - firstAmount, parent.Category)
                ];
            }
        }

        private void CloseTransactionSplitDialog()
        {
            if (isSavingTransactionSplit)
                return;

            splittingTransaction = null;
            splitChildren = [];
            transactionSplitErrorMessage = null;
        }

        private void AddTransactionSplitChild()
        {
            if (splittingTransaction == null)
                return;

            splitChildren.Add(new TransactionSplitChildEditor(
                splittingTransaction.Description,
                0m,
                splittingTransaction.Category));
        }

        private void RemoveTransactionSplitChild(int index)
        {
            if (index >= 0 && index < splitChildren.Count && splitChildren.Count > 2)
                splitChildren.RemoveAt(index);
        }

        private void OnTransactionSplitChildAmountChanged(int index, decimal? amount)
        {
            if (splittingTransaction == null || index < 0 || index >= splitChildren.Count)
                return;

            splitChildren[index].Amount = amount;
            if (!amount.HasValue)
                return;

            var parentAmount = GetTransactionAmount(splittingTransaction);
            var maximumChildAmount = parentAmount - 0.01m;
            var enteredAmount = decimal.Round(amount.Value, 2);
            splitChildren[index].Amount = enteredAmount;

            if (splitChildren.Count == 2 && enteredAmount >= 0.01m && enteredAmount <= maximumChildAmount)
            {
                var otherIndex = index == 0 ? 1 : 0;
                splitChildren[otherIndex].Amount = parentAmount - enteredAmount;
            }
        }

        private void ToggleTransactionSplitCategoryDropdown(int index)
        {
            if (index < 0 || index >= splitChildren.Count)
                return;

            var shouldOpen = !splitChildren[index].IsCategoryDropdownOpen;
            foreach (var child in splitChildren)
            {
                child.IsCategoryDropdownOpen = false;
                child.CategorySearch = null;
            }

            splitChildren[index].IsCategoryDropdownOpen = shouldOpen;
        }

        private void SelectTransactionSplitCategory(int index, string category)
        {
            if (index < 0 || index >= splitChildren.Count)
                return;

            splitChildren[index].Category = category;
            splitChildren[index].CategorySearch = null;
            splitChildren[index].IsCategoryDropdownOpen = false;
        }

        private async Task SaveTransactionSplitAsync()
        {
            if (splittingTransaction == null || isSavingTransactionSplit)
                return;

            var parentAmount = GetTransactionAmount(splittingTransaction);
            if (splitChildren.Count < 2)
            {
                transactionSplitErrorMessage = "Add at least two child transactions.";
                return;
            }

            if (splitChildren.Any(child => Clean(child.Description) == null || Clean(child.Category) == null || child.Amount is null or <= 0m))
            {
                transactionSplitErrorMessage = "Each child needs a description, category and positive amount.";
                return;
            }

            if (splitChildren.Sum(child => child.Amount ?? 0m) != parentAmount)
            {
                transactionSplitErrorMessage = $"Child amounts must total {FormatCurrency(parentAmount)} exactly.";
                return;
            }

            isSavingTransactionSplit = true;
            transactionSplitErrorMessage = null;
            try
            {
                await ZakaInsightsClient.PutAsync<SaveZInTransactionSplitRequest, IReadOnlyList<ZInTransaction>>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(splittingTransaction.ProviderKey)}/transactions/{splittingTransaction.Id}/split",
                    new SaveZInTransactionSplitRequest(splitChildren
                        .Select(child => new SaveZInTransactionSplitChildRequest(
                            child.Description.Trim(),
                            child.Amount!.Value,
                            child.Category.Trim()))
                        .ToList()));

                splittingTransaction = null;
                splitChildren = [];
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                transactionSplitErrorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionSplit = false;
            }
        }

        private async Task RevertTransactionSplitAsync()
        {
            if (splittingTransaction == null || !splittingTransaction.IsSplitParent || isSavingTransactionSplit)
                return;

            isSavingTransactionSplit = true;
            transactionSplitErrorMessage = null;
            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{Uri.EscapeDataString(splittingTransaction.ProviderKey)}/transactions/{splittingTransaction.Id}/split");
                splittingTransaction = null;
                splitChildren = [];
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                transactionSplitErrorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionSplit = false;
            }
        }

        private static decimal GetTransactionAmount(InsightTransactionRow transaction) =>
            Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? transaction.Fee ?? 0m);

        private void BeginTransactionDescriptionRevert(InsightTransactionRow transaction)
        {
            revertingDescriptionTransaction = transaction;
            applyDescriptionRevertToMatchingTransactions = false;
            errorMessage = null;
        }

        private void CancelTransactionDescriptionEdit()
        {
            editingDescriptionTransaction = null;
            editingDescriptionValue = string.Empty;
            applyDescriptionOverrideToMatchingTransactions = false;
        }

        private void CancelTransactionDescriptionRevert()
        {
            revertingDescriptionTransaction = null;
            applyDescriptionRevertToMatchingTransactions = false;
        }

        private void BeginTransactionCategoryEdit(InsightTransactionRow transaction)
        {
            editingTransactionCategoryKey = GetTransactionKey(transaction);
            editingTransactionCategoryTransaction = transaction;
            editingTransactionCategoryValue = transaction.Category;
            isTransactionCategoryDropdownOpen = false;
            transactionCategorySearch = null;
            applyCategoryOverrideToMatchingTransactions = false;
            applyCategoryOverrideToFutureTransactions = false;
            errorMessage = null;
        }

        private void BeginTransactionCategoryRevert(InsightTransactionRow transaction)
        {
            revertingCategoryTransaction = transaction;
            applyCategoryRevertToMatchingTransactions = false;
            errorMessage = null;
        }

        private void CancelTransactionCategoryEdit()
        {
            editingTransactionCategoryKey = null;
            editingTransactionCategoryTransaction = null;
            editingTransactionCategoryValue = string.Empty;
            isTransactionCategoryDropdownOpen = false;
            transactionCategorySearch = null;
            applyCategoryOverrideToMatchingTransactions = false;
            applyCategoryOverrideToFutureTransactions = false;
            CloseProviderCategoryDialog();
        }

        private void CancelTransactionCategoryRevert()
        {
            revertingCategoryTransaction = null;
            applyCategoryRevertToMatchingTransactions = false;
        }

        private void ToggleTransactionCategoryDropdown()
        {
            isTransactionCategoryDropdownOpen = !isTransactionCategoryDropdownOpen;
        }

        private void SelectTransactionCategoryOption(string category)
        {
            editingTransactionCategoryValue = category;
            isTransactionCategoryDropdownOpen = false;
            transactionCategorySearch = null;
        }

        private void OpenCustomTransactionCategoryDialog()
        {
            providerCategoryDialogName = string.Empty;
            providerCategoryDialogErrorMessage = null;
            editingProviderCategory = null;
            deletingProviderCategory = null;
            isProviderCategoryDialogOpen = true;
        }

        private async Task OpenOverrideHistoryDialogAsync(InsightTransactionRow transaction)
        {
            overrideHistoryTransaction = transaction;
            overrideHistory = Array.Empty<ZInTransactionOverrideHistoryEntry>();
            overrideHistoryErrorMessage = null;
            isLoadingOverrideHistory = true;
            try
            {
                overrideHistory = await ZakaInsightsClient.GetAsync<IReadOnlyList<ZInTransactionOverrideHistoryEntry>>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/override-history");
            }
            catch (Exception ex)
            {
                overrideHistoryErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingOverrideHistory = false;
            }
        }

        private void CloseOverrideHistoryDialog()
        {
            overrideHistoryTransaction = null;
            overrideHistory = Array.Empty<ZInTransactionOverrideHistoryEntry>();
            overrideHistoryErrorMessage = null;
        }

        private static string FormatOverrideTooltip(string field, DateTime? changedAtUtc) =>
            changedAtUtc.HasValue
                ? $"{field} overridden on {changedAtUtc.Value.ToLocalTime():dd MMM yyyy, HH:mm}. Click to view history."
                : $"{field} override predates history tracking. Click to view available history.";

        private static string FormatOverrideHistoryValue(
            InsightTransactionRow transaction,
            ZInTransactionOverrideHistoryEntry entry,
            string? value) =>
            value ?? (string.Equals(entry.Field, "Description", StringComparison.OrdinalIgnoreCase)
                ? transaction.OriginalDescription
                : transaction.OriginalCategory);

        private void OpenEditCustomTransactionCategoryDialog(CustomTransactionCategory category)
        {
            editingProviderCategory = category;
            deletingProviderCategory = null;
            providerCategoryDialogName = category.Name;
            providerCategoryDialogErrorMessage = null;
            isProviderCategoryDialogOpen = true;
        }

        private void OpenDeleteCustomTransactionCategoryDialog(CustomTransactionCategory category)
        {
            editingProviderCategory = null;
            deletingProviderCategory = category;
            providerCategoryDialogName = string.Empty;
            providerCategoryDialogErrorMessage = null;
            isProviderCategoryDialogOpen = true;
        }

        private void CloseProviderCategoryDialog()
        {
            isProviderCategoryDialogOpen = false;
            providerCategoryDialogName = string.Empty;
            providerCategoryDialogErrorMessage = null;
            editingProviderCategory = null;
            deletingProviderCategory = null;
        }

        private async Task SaveProviderCategoryAsync()
        {
            if (isSavingProviderCategory)
            {
                return;
            }

            var cleanCategory = Clean(providerCategoryDialogName);
            if (cleanCategory == null)
            {
                providerCategoryDialogErrorMessage = "Category is required.";
                return;
            }

            isSavingProviderCategory = true;
            providerCategoryDialogErrorMessage = null;
            var wasEditing = editingProviderCategory != null;

            try
            {
                if (editingProviderCategory == null)
                {
                    _ = await ZakaInsightsClient.PostAsync<SaveCustomTransactionCategoryRequest, CustomTransactionCategory>(
                        "api/transaction-categories/custom",
                        new SaveCustomTransactionCategoryRequest(cleanCategory));
                }
                else
                {
                    _ = await ZakaInsightsClient.PutAsync<SaveCustomTransactionCategoryRequest, CustomTransactionCategory>(
                        $"api/transaction-categories/custom/{editingProviderCategory.Id}",
                        new SaveCustomTransactionCategoryRequest(cleanCategory));
                }

                CloseProviderCategoryDialog();
                await LoadCategorizationAsync();
                if (wasEditing)
                {
                    await RefreshTransactionViewsAfterTransactionChangeAsync();
                }
            }
            catch (Exception ex)
            {
                providerCategoryDialogErrorMessage = ex.Message;
            }
            finally
            {
                isSavingProviderCategory = false;
            }
        }

        private async Task DeleteProviderCategoryAsync(CustomTransactionCategory category)
        {
            if (isDeletingProviderCategory)
            {
                return;
            }

            isDeletingProviderCategory = true;
            providerCategoryDialogErrorMessage = null;
            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/transaction-categories/custom/{category.Id}");
                CloseProviderCategoryDialog();
                await LoadCategorizationAsync();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                providerCategoryDialogErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingProviderCategory = false;
            }
        }

        private async Task OnTransactionCategoryEditKeyDown(
            KeyboardEventArgs args,
            InsightTransactionRow transaction)
        {
            if (args.Key == "Enter")
            {
                await SaveTransactionCategoryAsync();
            }
            else if (args.Key == "Escape")
            {
                CancelTransactionCategoryEdit();
            }
        }

        private async Task SaveTransactionCategoryAsync()
        {
            if (isSavingTransactionCategory || editingTransactionCategoryTransaction == null)
            {
                return;
            }

            var transaction = editingTransactionCategoryTransaction;
            var cleanCategory = Clean(editingTransactionCategoryValue);
            if (cleanCategory == null)
            {
                errorMessage = "Category is required.";
                return;
            }

            isSavingTransactionCategory = true;
            errorMessage = null;

            try
            {
                await ZakaInsightsClient.PutAsync<UpdateZInTransactionCategoryOverrideRequest, ZInTransaction>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/category-override",
                    new UpdateZInTransactionCategoryOverrideRequest(
                        cleanCategory,
                        applyCategoryOverrideToMatchingTransactions,
                        applyCategoryOverrideToFutureTransactions));

                AddTransactionProviderCategoryOption(transaction.ProviderKey, cleanCategory);
                CancelTransactionCategoryEdit();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionCategory = false;
            }
        }

        private async Task RevertTransactionCategoryAsync(InsightTransactionRow transaction)
        {
            if (isSavingTransactionCategory)
            {
                return;
            }

            isSavingTransactionCategory = true;
            errorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/category-override?applyToMatchingTransactions={applyCategoryRevertToMatchingTransactions.ToString().ToLowerInvariant()}");

                CancelTransactionCategoryRevert();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionCategory = false;
            }
        }

        private void AddTransactionProviderCategoryOption(string providerKey, string category)
        {
            var option = categoryRuleOptions.FirstOrDefault(item =>
                string.Equals(GetProviderKey(item.Provider), providerKey, StringComparison.OrdinalIgnoreCase));
            if (option == null || option.TransactionTypes.Contains(category, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            categoryRuleOptions = categoryRuleOptions
                .Select(item => !string.Equals(GetProviderKey(item.Provider), providerKey, StringComparison.OrdinalIgnoreCase)
                    ? item
                    : item with
                    {
                        TransactionTypes = item.TransactionTypes
                            .Concat([category])
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(value => value)
                            .ToList()
                    })
                .ToList();
        }

        private async Task SaveTransactionDescriptionAsync(InsightTransactionRow transaction)
        {
            if (isSavingTransactionDescription)
            {
                return;
            }

            var cleanDescription = Clean(editingDescriptionValue);
            if (cleanDescription == null)
            {
                errorMessage = "Description is required.";
                return;
            }

            isSavingTransactionDescription = true;
            errorMessage = null;

            try
            {
                await ZakaInsightsClient.PutAsync<UpdateZInTransactionDescriptionOverrideRequest, ZInTransaction>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/description-override",
                    new UpdateZInTransactionDescriptionOverrideRequest(
                        cleanDescription,
                        applyDescriptionOverrideToMatchingTransactions));

                CancelTransactionDescriptionEdit();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionDescription = false;
            }
        }

        private async Task RevertTransactionDescriptionAsync(InsightTransactionRow transaction)
        {
            if (isSavingTransactionDescription)
            {
                return;
            }

            isSavingTransactionDescription = true;
            errorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/description-override?applyToMatchingTransactions={applyDescriptionRevertToMatchingTransactions.ToString().ToLowerInvariant()}");

                CancelTransactionDescriptionRevert();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionDescription = false;
            }
        }

        private async Task RefreshTransactionViewsAfterTransactionChangeAsync()
        {
            if (activeView == InsightView.Transactions)
            {
                await LoadInsightsAsync();
                return;
            }

            if (activeView == InsightView.Categories && SelectedTransactionCategory != null)
            {
                await LoadSelectedCategoryTransactionsAsync();
            }
        }

        private static string GetTransactionKey(InsightTransactionRow transaction) =>
            $"{transaction.ProviderKey}:{transaction.Id}";

        private async Task LoadAccountsAsync()
        {
            if (!hasLoadedAccounts)
            {
                availableAccountOptions = await ZakaInsightsClient.GetAsync<IReadOnlyList<ZInAccount>>(
                    "api/financial-data/accounts");

                availableAccountOptions = availableAccountOptions
                    .OrderBy(account => account.Provider)
                    .ThenBy(account => account.AccountNumber)
                    .ToList();
                hasLoadedAccounts = true;
            }

            var availableProviderKeys = ProviderOptions.ToHashSet(StringComparer.OrdinalIgnoreCase);
            selectedProviderKeys.RemoveWhere(provider => !availableProviderKeys.Contains(provider));
            if (selectedProviderKeys.Count == 0)
            {
                selectedProviderKeys.UnionWith(availableProviderKeys);
            }

            accountOptions = availableAccountOptions
                .Where(account => selectedProviderKeys.Contains(account.Provider))
                .ToList();

            if (accountOptions.Count == 0)
            {
                selectedAccountKeys.Clear();
                accountType = null;
                return;
            }

            var validAccountKeys = accountOptions
                .Select(GetAccountKey)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            selectedAccountKeys.RemoveWhere(accountKey => !validAccountKeys.Contains(accountKey));

            if (selectedAccountKeys.Count == 0)
            {
                SetSelectedAccounts(GetDefaultAccounts().Select(GetAccountKey));
                return;
            }

            SetSelectedAccounts(selectedAccountKeys);
        }

        private async Task LoadCategorizationAsync()
        {
            try
            {
                transactionCategories = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategory>>("api/transaction-categories");
                categoryRuleOptions = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategoryRuleOptions>>("api/transaction-categories/rule-options");
                customTransactionCategories = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<CustomTransactionCategory>>("api/transaction-categories/custom");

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
            transactionReferenceKeys.Clear();
            var currentAccountKeys = selectedAccountKeys.ToList();
            fromDate = CurrentMonthStart;
            toDate = DateTime.Today;
            transactionDateRangeKey = CurrentMonthKey;
            classification = null;
            description = null;
            isCredit = null;
            minimumAmount = null;
            maximumAmount = null;
            sortDirection = TransactionSortDirection.Descending;
            sortBy = nameof(ZInTransactionSortBy.Date);

            if (currentAccountKeys.Count > 0)
            {
                SetSelectedAccounts(currentAccountKeys);
            }
            else if (accountOptions.Any())
            {
                SetSelectedAccounts(GetDefaultAccounts().Select(GetAccountKey));
            }

            await LoadInsightsAsync();
        }

        private void SetSelectedAccounts(IEnumerable<string> selectedAccounts)
        {
            selectedAccountKeys = selectedAccounts
                .Select(Clean)
                .Where(accountKey => accountKey != null)
                .Select(accountKey => accountKey!)
                .Where(accountKey => accountOptions.Any(account =>
                    string.Equals(GetAccountKey(account), accountKey, StringComparison.OrdinalIgnoreCase)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selectedAccountTypes = accountOptions
                .Where(account => selectedAccountKeys.Contains(GetAccountKey(account)))
                .Select(account => account.AccountType)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            accountType = selectedAccountTypes.Count == 1 ? selectedAccountTypes[0] : null;
        }

        private IReadOnlyList<ZInAccount> GetDefaultAccounts()
        {
            return accountOptions;
        }

        private IReadOnlyList<string> GetSelectedAccountNumbers(string providerKey)
        {
            return accountOptions
                .Where(account => string.Equals(account.Provider, providerKey, StringComparison.OrdinalIgnoreCase))
                .Where(account => selectedAccountKeys.Contains(GetAccountKey(account)))
                .Select(account => account.AccountNumber)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void RestoreFilterState()
        {
            var snapshot = FilterState.Snapshot;
            if (snapshot == null)
            {
                return;
            }

            selectedProviderKeys = snapshot.ProviderKeys
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            selectedAccountKeys = snapshot.AccountNumbers
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            accountType = snapshot.AccountType;
            fromDate = snapshot.FromDate;
            toDate = snapshot.ToDate;
            transactionDateRangeKey = InferDateRangeKey(fromDate, toDate);
            classification = snapshot.Category;
            description = snapshot.Description;
            isCredit = snapshot.IsCredit;
            minimumAmount = snapshot.MinimumAmount;
            maximumAmount = snapshot.MaximumAmount;
            sortBy = snapshot.SortBy;
            sortDirection = snapshot.SortDirection;
            filtersExpanded = snapshot.FiltersExpanded;
            categoryFromDate = snapshot.CategoryFromDate;
            categoryToDate = snapshot.CategoryToDate;
            categoryDateRangeKey = InferDateRangeKey(categoryFromDate, categoryToDate);
        }

        private void ApplyInitialTransactionQuery()
        {
            var transactionReferences = ParseTransactionReferences(InitialTransactionReferences);
            var provider = Clean(InitialProvider);
            var accountNumber = Clean(InitialAccountNumber);
            var hasTransactionQuery =
                transactionReferences.Count > 0 ||
                !string.IsNullOrWhiteSpace(provider) ||
                !string.IsNullOrWhiteSpace(accountNumber) ||
                !string.IsNullOrWhiteSpace(InitialFromDate) ||
                !string.IsNullOrWhiteSpace(InitialToDate);

            if (!hasTransactionQuery)
            {
                return;
            }

            activeView = InsightView.Transactions;

            if (transactionReferences.Count > 0)
            {
                transactionReferenceKeys = transactionReferences
                    .Select(reference => $"{reference.Provider}:{reference.TransactionId}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                selectedProviderKeys = transactionReferences
                    .Select(reference => reference.Provider)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                fromDate = transactionReferences.Min(reference => reference.Date).Date;
                toDate = transactionReferences.Max(reference => reference.Date).Date;
            }

            if (!string.IsNullOrWhiteSpace(provider))
            {
                selectedProviderKeys = new HashSet<string>([provider], StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(accountNumber))
                {
                    selectedAccountKeys = new HashSet<string>(
                        [$"{provider}:{accountNumber}"],
                        StringComparer.OrdinalIgnoreCase);
                }
            }

            if (TryParseQueryDate(InitialFromDate, out var queryFromDate))
            {
                fromDate = queryFromDate;
            }

            if (TryParseQueryDate(InitialToDate, out var queryToDate))
            {
                toDate = queryToDate;
            }

            transactionDateRangeKey = InferDateRangeKey(fromDate, toDate);
            filtersExpanded = true;
        }

        private static IReadOnlyList<TransactionReference> ParseTransactionReferences(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return [];
            }

            var references = new List<TransactionReference>();

            foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var components = part.Split(':', StringSplitOptions.TrimEntries);
                if (components.Length != 3 ||
                    !int.TryParse(components[1], out var transactionId) ||
                    transactionId <= 0 ||
                    !DateTime.TryParseExact(
                        components[2],
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var date))
                {
                    continue;
                }

                var provider = Clean(components[0]);
                if (provider != null)
                {
                    references.Add(new TransactionReference(provider, transactionId, date));
                }
            }

            return references
                .DistinctBy(reference => $"{reference.Provider}:{reference.TransactionId}", StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void CaptureFilterState()
        {
            FilterState.Snapshot = new InsightsFilterSnapshot(
                selectedProviderKeys.OrderBy(value => value).ToList(),
                selectedAccountKeys.OrderBy(value => value).ToList(),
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
                false,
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

        private void SetCategoryWorkspaceView(CategoryWorkspaceView view)
        {
            categoryWorkspaceView = view;
            filtersExpanded = false;
        }

        private string GetCategoryWorkspaceButtonClass(CategoryWorkspaceView view)
        {
            return categoryWorkspaceView == view ? "active-view-button" : string.Empty;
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

        private static string GetCategoryIcon(string? icon)
        {
            var selectedIcon = CategoryIconOptions.FirstOrDefault(option =>
                string.Equals(option.Key, icon, StringComparison.OrdinalIgnoreCase));

            return selectedIcon?.Icon ?? Icons.Material.Rounded.Category;
        }

        private static string GetCategoryIconLabel(string? icon)
        {
            var selectedIcon = CategoryIconOptions.FirstOrDefault(option =>
                string.Equals(option.Key, icon, StringComparison.OrdinalIgnoreCase));

            return selectedIcon?.Label ?? CategoryIconOptions[0].Label;
        }

        private static IReadOnlyList<CategoryIconOption> FilterIconOptions(
            IReadOnlyList<CategoryIconOption> options,
            string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return options;
            }

            var value = search.Trim();
            return options
                .Where(option =>
                    option.Label.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                    option.Key.Contains(value, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private string GetCategoryIconOptionClass(CategoryIconOption option)
        {
            return string.Equals(option.Key, categoryIcon, StringComparison.OrdinalIgnoreCase)
                ? "selected"
                : string.Empty;
        }

        private bool CanNavigateBackCategory => categoryNavigationBackIds.Count > 0;

        private bool CanNavigateForwardCategory => categoryNavigationForwardIds.Count > 0;

        private async Task SelectTransactionCategory(int categoryId)
        {
            categoryNavigationBackIds = [];
            categoryNavigationForwardIds = [];
            await SelectTransactionCategoryCore(categoryId);
        }

        private async Task OnCategoryListSearchChanged(ChangeEventArgs args)
        {
            categoryListSearch = args.Value?.ToString();
            var previousCategoryId = selectedCategoryId;
            var visibleCategories = VisibleTransactionCategories;

            if (!selectedCategoryId.HasValue ||
                visibleCategories.All(category => category.Id != selectedCategoryId.Value))
            {
                selectedCategoryId = visibleCategories.FirstOrDefault()?.Id;
                categoryNavigationBackIds = [];
                categoryNavigationForwardIds = [];
            }

            if (previousCategoryId != selectedCategoryId)
            {
                categoryDetailView = CategoryDetailView.Transactions;
                await LoadSelectedCategoryTransactionsAsync();
            }
        }

        private async Task LoadTransactionOverrideRulesAsync()
        {
            isLoadingOverrideRules = true;
            overrideRulesErrorMessage = null;

            try
            {
                transactionOverrideRules = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<ZInTransactionOverrideRule>>(
                        "api/financial-data/transaction-override-rules");
            }
            catch (Exception ex)
            {
                transactionOverrideRules = [];
                overrideRulesErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingOverrideRules = false;
            }
        }

        private async Task LoadTransferWorkspaceAsync()
        {
            isLoadingTransferRules = true;
            transferRulesErrorMessage = null;

            try
            {
                var rulesTask = ZakaInsightsClient.GetAsync<IReadOnlyList<ZInTransferRule>>(
                    "api/financial-data/transfer-rules");
                var systemRulesTask = ZakaInsightsClient.GetAsync<IReadOnlyList<ZInSystemTransferRule>>(
                    "api/financial-data/system-transfer-rules");
                var accountsTask = ZakaInsightsClient.GetAsync<IReadOnlyList<ZInAccount>>(
                    "api/financial-data/accounts");

                await Task.WhenAll(rulesTask, systemRulesTask, accountsTask);
                transferRules = await rulesTask;
                systemTransferRules = await systemRulesTask;
                transferAccountOptions = (await accountsTask)
                    .OrderBy(account => FormatProviderName(account.Provider))
                    .ThenBy(account => account.AccountType)
                    .ThenBy(account => account.AccountNumber)
                    .ToList();
            }
            catch (Exception ex)
            {
                transferRules = [];
                systemTransferRules = [];
                transferAccountOptions = [];
                transferRulesErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingTransferRules = false;
            }
        }

        private void SetTransferWorkspaceView(TransferWorkspaceView view)
        {
            transferWorkspaceView = view;
            transferRulesErrorMessage = null;
        }

        private void OpenAddTransferRuleDialog()
        {
            editingTransferRule = null;
            transferRuleName = string.Empty;
            transferRuleType = TransferRuleType.InterAccount;
            sourceTransferAccountKey = null;
            destinationTransferAccountKey = null;
            sourceTransferTransactionId = null;
            destinationTransferTransactionId = null;
            sourceTransferTransactionSearch = null;
            destinationTransferTransactionSearch = null;
            sourceTransferTransactions = [];
            destinationTransferTransactions = [];
            applyTransferRuleToExistingTransactions = true;
            applyTransferRuleToFutureTransactions = true;
            transferRuleDialogStep = 1;
            transferRulesErrorMessage = null;
            isTransferRuleDialogOpen = true;
        }

        private void OpenEditTransferRuleDialog(ZInTransferRule rule)
        {
            editingTransferRule = rule;
            transferRuleName = rule.Name;
            transferRuleType = rule.Type;
            sourceTransferAccountKey = BuildTransferAccountKey(rule.SourceProvider, rule.SourceAccountNumber);
            destinationTransferAccountKey = BuildTransferAccountKey(
                rule.DestinationProvider,
                rule.DestinationAccountNumber);
            sourceTransferTransactionId = null;
            destinationTransferTransactionId = null;
            sourceTransferTransactionSearch = null;
            destinationTransferTransactionSearch = null;
            sourceTransferTransactions = [];
            destinationTransferTransactions = [];
            applyTransferRuleToExistingTransactions = rule.ApplyToExistingTransactions;
            applyTransferRuleToFutureTransactions = rule.ApplyToFutureTransactions;
            transferRuleDialogStep = 1;
            transferRulesErrorMessage = null;
            isTransferRuleDialogOpen = true;
        }

        private void CloseTransferRuleDialog()
        {
            if (isSavingTransferRule)
            {
                return;
            }

            isTransferRuleDialogOpen = false;
            editingTransferRule = null;
            transferRulesErrorMessage = null;
        }

        private Task OnTransferRuleTypeChanged(TransferRuleType type)
        {
            transferRuleType = type;
            sourceTransferAccountKey = null;
            destinationTransferAccountKey = null;
            sourceTransferTransactionId = null;
            destinationTransferTransactionId = null;
            return Task.CompletedTask;
        }

        private Task OnSourceTransferAccountChanged(string? accountKey)
        {
            sourceTransferAccountKey = accountKey;
            sourceTransferTransactionId = null;
            destinationTransferTransactionId = null;

            if (destinationTransferAccountKey != null &&
                !IsDestinationAccountAllowed(destinationTransferAccountKey))
            {
                destinationTransferAccountKey = null;
            }

            return Task.CompletedTask;
        }

        private Task OnDestinationTransferAccountChanged(string? accountKey)
        {
            destinationTransferAccountKey = accountKey;
            destinationTransferTransactionId = null;
            return Task.CompletedTask;
        }

        private Task<IEnumerable<string>> SearchSourceTransferAccountsAsync(
            string? value,
            CancellationToken ct)
        {
            _ = ct;
            return Task.FromResult(SearchTransferAccounts(transferAccountOptions, value));
        }

        private Task<IEnumerable<string>> SearchDestinationTransferAccountsAsync(
            string? value,
            CancellationToken ct)
        {
            _ = ct;
            var accounts = transferAccountOptions
                .Where(account => IsDestinationAccountAllowed(GetAccountKey(account)))
                .ToList();
            return Task.FromResult(SearchTransferAccounts(accounts, value));
        }

        private IEnumerable<string> SearchTransferAccounts(
            IEnumerable<ZInAccount> accounts,
            string? value)
        {
            var search = Clean(value);
            return accounts
                .Where(account => search == null ||
                    FormatTransferAccount(account).Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(GetAccountKey)
                .Take(50)
                .ToList();
        }

        private bool IsDestinationAccountAllowed(string accountKey)
        {
            var source = GetTransferAccount(sourceTransferAccountKey);
            var destination = GetTransferAccount(accountKey);
            if (source == null || destination == null ||
                string.Equals(GetAccountKey(source), GetAccountKey(destination), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var sameProvider = string.Equals(
                source.Provider,
                destination.Provider,
                StringComparison.OrdinalIgnoreCase);
            return transferRuleType == TransferRuleType.InterAccount
                ? sameProvider
                : !sameProvider;
        }

        private ZInAccount? GetTransferAccount(string? accountKey)
        {
            return accountKey == null
                ? null
                : transferAccountOptions.FirstOrDefault(account =>
                    string.Equals(GetAccountKey(account), accountKey, StringComparison.OrdinalIgnoreCase));
        }

        private string FormatTransferAccountKey(string accountKey)
        {
            var account = GetTransferAccount(accountKey);
            return account == null ? accountKey : FormatTransferAccount(account);
        }

        private static string FormatTransferAccount(ZInAccount account)
        {
            var suffix = account.AccountNumber.Length <= 4
                ? account.AccountNumber
                : account.AccountNumber[^4..];
            return $"{FormatProviderName(account.Provider)} · {account.AccountType} · {suffix}";
        }

        private static string BuildTransferAccountKey(string provider, string accountNumber)
        {
            return $"{GetProviderKey(provider)}:{accountNumber}";
        }

        private async Task ContinueTransferRuleDialogAsync()
        {
            var sourceAccount = GetTransferAccount(sourceTransferAccountKey);
            var destinationAccount = GetTransferAccount(destinationTransferAccountKey);
            if (Clean(transferRuleName) == null)
            {
                transferRulesErrorMessage = "Transfer rule name is required.";
                return;
            }

            if (sourceAccount == null || destinationAccount == null)
            {
                transferRulesErrorMessage = "Select a source and destination account.";
                return;
            }

            if (!IsDestinationAccountAllowed(GetAccountKey(destinationAccount)))
            {
                transferRulesErrorMessage = transferRuleType == TransferRuleType.InterAccount
                    ? "Inter-account rules require two accounts from the same bank."
                    : "Cross-bank rules require accounts from different banks.";
                return;
            }

            isLoadingTransferTransactions = true;
            transferRulesErrorMessage = null;
            try
            {
                var sourceTask = LoadTransferTransactionsAsync(sourceAccount, ZInTransactionFlow.MoneyOut);
                var destinationTask = LoadTransferTransactionsAsync(destinationAccount, ZInTransactionFlow.MoneyIn);
                await Task.WhenAll(sourceTask, destinationTask);
                sourceTransferTransactions = await sourceTask;
                destinationTransferTransactions = await destinationTask;

                if (editingTransferRule != null)
                {
                    sourceTransferTransactionId = FindRuleTransaction(
                        sourceTransferTransactions,
                        editingTransferRule.SourceDescription,
                        editingTransferRule.SourceCategory)?.Id;
                    destinationTransferTransactionId = FindRuleTransaction(
                        destinationTransferTransactions,
                        editingTransferRule.DestinationDescription,
                        editingTransferRule.DestinationCategory)?.Id;
                }

                transferRuleDialogStep = 2;
            }
            catch (Exception ex)
            {
                transferRulesErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingTransferTransactions = false;
            }
        }

        private async Task<IReadOnlyList<ZInTransaction>> LoadTransferTransactionsAsync(
            ZInAccount account,
            ZInTransactionFlow flow)
        {
            var result = await ZakaInsightsClient.PostAsync<ZInTransactionFilter, ZInTransactionQueryResult>(
                $"api/financial-data/providers/{Uri.EscapeDataString(account.Provider)}/transactions/query",
                new ZInTransactionFilter
                {
                    AccountNumbers = [account.AccountNumber],
                    Flow = flow,
                    Sort = new ZInTransactionSort(
                        ZInTransactionSortBy.Date,
                        TransactionSortDirection.Descending)
                });

            return result.Transactions
                .Where(transaction => transaction.IsReportable)
                .ToList();
        }

        private static ZInTransaction? FindRuleTransaction(
            IEnumerable<ZInTransaction> transactions,
            string description,
            string category)
        {
            return transactions.FirstOrDefault(transaction =>
                string.Equals(transaction.Description, description, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(transaction.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        private static IReadOnlyList<ZInTransaction> FilterTransferTransactions(
            IEnumerable<ZInTransaction> transactions,
            string? search)
        {
            var value = Clean(search);
            return transactions
                .GroupBy(
                    transaction => $"{transaction.Description.Trim()}\u001F{transaction.Category.Trim()}",
                    StringComparer.OrdinalIgnoreCase)
                .Select(group => group
                    .OrderByDescending(transaction => transaction.Date)
                    .ThenByDescending(transaction => transaction.Id)
                    .First())
                .Where(transaction => value == null ||
                    transaction.Description.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                    transaction.Category.Contains(value, StringComparison.OrdinalIgnoreCase))
                .OrderBy(transaction => transaction.Description, StringComparer.OrdinalIgnoreCase)
                .ThenBy(transaction => transaction.Category, StringComparer.OrdinalIgnoreCase)
                .Take(100)
                .ToList();
        }

        private void ReturnToTransferRuleAccounts()
        {
            transferRuleDialogStep = 1;
            transferRulesErrorMessage = null;
        }

        private async Task SaveTransferRuleAsync()
        {
            if (isSavingTransferRule)
            {
                return;
            }

            var sourceAccount = GetTransferAccount(sourceTransferAccountKey);
            var destinationAccount = GetTransferAccount(destinationTransferAccountKey);
            if (sourceAccount == null || destinationAccount == null ||
                !sourceTransferTransactionId.HasValue ||
                !destinationTransferTransactionId.HasValue)
            {
                transferRulesErrorMessage = "Select one source and one destination transaction.";
                return;
            }

            if (!applyTransferRuleToExistingTransactions && !applyTransferRuleToFutureTransactions)
            {
                transferRulesErrorMessage = "Select existing transactions, future transactions, or both.";
                return;
            }

            isSavingTransferRule = true;
            transferRulesErrorMessage = null;
            try
            {
                var request = new SaveZInTransferRuleRequest(
                    transferRuleName.Trim(),
                    transferRuleType,
                    sourceAccount.Provider,
                    sourceAccount.AccountNumber,
                    sourceTransferTransactionId.Value,
                    destinationAccount.Provider,
                    destinationAccount.AccountNumber,
                    destinationTransferTransactionId.Value,
                    applyTransferRuleToExistingTransactions,
                    applyTransferRuleToFutureTransactions);

                if (editingTransferRule == null)
                {
                    _ = await ZakaInsightsClient.PostAsync<SaveZInTransferRuleRequest, ZInTransferRule>(
                        "api/financial-data/transfer-rules",
                        request);
                }
                else
                {
                    _ = await ZakaInsightsClient.PutAsync<SaveZInTransferRuleRequest, ZInTransferRule>(
                        $"api/financial-data/transfer-rules/{editingTransferRule.Id}",
                        request);
                }

                isTransferRuleDialogOpen = false;
                editingTransferRule = null;
                await LoadTransferWorkspaceAsync();
                await LoadInsightsAsync();
            }
            catch (Exception ex)
            {
                transferRulesErrorMessage = ex.Message;
            }
            finally
            {
                isSavingTransferRule = false;
            }
        }

        private void OpenDeleteTransferRuleDialog(ZInTransferRule rule)
        {
            transferRulePendingDeletion = rule;
            transferRulesErrorMessage = null;
        }

        private void CloseDeleteTransferRuleDialog()
        {
            if (!isDeletingTransferRule)
            {
                transferRulePendingDeletion = null;
                transferRulesErrorMessage = null;
            }
        }

        private async Task ConfirmDeleteTransferRuleAsync()
        {
            if (transferRulePendingDeletion == null || isDeletingTransferRule)
            {
                return;
            }

            isDeletingTransferRule = true;
            transferRulesErrorMessage = null;
            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/transfer-rules/{transferRulePendingDeletion.Id}");
                transferRulePendingDeletion = null;
                await LoadTransferWorkspaceAsync();
                await LoadInsightsAsync();
            }
            catch (Exception ex)
            {
                transferRulesErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingTransferRule = false;
            }
        }

        private static string FormatTransferRuleType(TransferRuleType type)
        {
            return type == TransferRuleType.InterAccount ? "Inter-account" : "Cross-bank";
        }

        private static string FormatTransferRuleScope(ZInTransferRule rule)
        {
            if (rule.ApplyToExistingTransactions && rule.ApplyToFutureTransactions)
            {
                return "Existing & future";
            }

            return rule.ApplyToExistingTransactions ? "Existing" : "Future";
        }

        private async Task LoadTransactionNameRulesAsync()
        {
            isLoadingTransactionNameRules = true;
            transactionNameRulesErrorMessage = null;

            try
            {
                transactionNameRules = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<ZInTransactionNameRule>>(
                        "api/financial-data/transaction-name-rules");
            }
            catch (Exception ex)
            {
                transactionNameRules = [];
                transactionNameRulesErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingTransactionNameRules = false;
            }
        }

        private void BeginTransactionNameEdit(InsightTransactionRow transaction)
        {
            editingTransactionNameTransaction = transaction;
            editingTransactionNameRule = null;
            editingTransactionNameValue = transaction.NameOverride ?? string.Empty;
            applyTransactionNameToMatchingTransactions = false;
            applyTransactionNameToFutureTransactions = false;
            transactionNameRulesErrorMessage = null;
            errorMessage = null;
        }

        private void BeginTransactionNameRuleEdit(ZInTransactionNameRule rule)
        {
            editingTransactionNameRule = rule;
            editingTransactionNameTransaction = null;
            editingTransactionNameValue = rule.Name;
            applyTransactionNameToFutureTransactions = rule.ApplyToFutureTransactions;
            transactionNameRulesErrorMessage = null;
        }

        private void CancelTransactionNameDialog()
        {
            editingTransactionNameTransaction = null;
            editingTransactionNameRule = null;
            editingTransactionNameValue = string.Empty;
            applyTransactionNameToMatchingTransactions = false;
            applyTransactionNameToFutureTransactions = false;
        }

        private async Task SaveTransactionNameAsync(InsightTransactionRow transaction)
        {
            if (isSavingTransactionName)
            {
                return;
            }

            var cleanName = Clean(editingTransactionNameValue);
            if (cleanName == null)
            {
                errorMessage = "Transaction name is required.";
                return;
            }

            isSavingTransactionName = true;
            errorMessage = null;

            try
            {
                await ZakaInsightsClient.PutAsync<UpdateZInTransactionNameRequest, ZInTransaction>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transaction.ProviderKey)}/transactions/{transaction.Id}/name",
                    new UpdateZInTransactionNameRequest(
                        cleanName,
                        applyTransactionNameToMatchingTransactions,
                        applyTransactionNameToFutureTransactions));

                CancelTransactionNameDialog();
                await RefreshTransactionViewsAfterTransactionChangeAsync();
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionName = false;
            }
        }

        private async Task SaveTransactionNameRuleAsync()
        {
            if (editingTransactionNameRule == null || isSavingTransactionNameRule)
            {
                return;
            }

            var cleanName = Clean(editingTransactionNameValue);
            if (cleanName == null)
            {
                transactionNameRulesErrorMessage = "Transaction name is required.";
                return;
            }

            isSavingTransactionNameRule = true;
            transactionNameRulesErrorMessage = null;

            try
            {
                await ZakaInsightsClient.PutAsync<UpdateZInTransactionNameRuleRequest, object>(
                    $"api/financial-data/providers/{Uri.EscapeDataString(editingTransactionNameRule.Provider)}/transaction-name-rules/{editingTransactionNameRule.Id}",
                    new UpdateZInTransactionNameRuleRequest(
                        cleanName,
                        applyTransactionNameToFutureTransactions));

                CancelTransactionNameDialog();
                await LoadTransactionNameRulesAsync();
            }
            catch (Exception ex)
            {
                transactionNameRulesErrorMessage = ex.Message;
            }
            finally
            {
                isSavingTransactionNameRule = false;
            }
        }

        private void OpenDeleteTransactionNameRuleDialog(ZInTransactionNameRule rule)
        {
            transactionNameRulePendingDeletion = rule;
            transactionNameRulesErrorMessage = null;
        }

        private void CloseDeleteTransactionNameRuleDialog()
        {
            if (isDeletingTransactionNameRule)
            {
                return;
            }

            transactionNameRulePendingDeletion = null;
            transactionNameRulesErrorMessage = null;
        }

        private async Task ConfirmDeleteTransactionNameRuleAsync()
        {
            if (transactionNameRulePendingDeletion == null || isDeletingTransactionNameRule)
            {
                return;
            }

            isDeletingTransactionNameRule = true;
            transactionNameRulesErrorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{Uri.EscapeDataString(transactionNameRulePendingDeletion.Provider)}/transaction-name-rules/{transactionNameRulePendingDeletion.Id}");
                transactionNameRulePendingDeletion = null;
                await LoadTransactionNameRulesAsync();
            }
            catch (Exception ex)
            {
                transactionNameRulesErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingTransactionNameRule = false;
            }
        }

        private void OpenCancelOverrideRuleDialog(ZInTransactionOverrideRule rule)
        {
            overrideRulePendingCancellation = rule;
            overrideRulesErrorMessage = null;
            isCancelOverrideRuleDialogOpen = true;
        }

        private void CloseCancelOverrideRuleDialog()
        {
            if (isCancellingOverrideRule)
            {
                return;
            }

            overrideRulePendingCancellation = null;
            overrideRulesErrorMessage = null;
            isCancelOverrideRuleDialogOpen = false;
        }

        private async Task ConfirmCancelOverrideRuleAsync()
        {
            if (overrideRulePendingCancellation == null || isCancellingOverrideRule)
            {
                return;
            }

            isCancellingOverrideRule = true;
            overrideRulesErrorMessage = null;

            try
            {
                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{Uri.EscapeDataString(overrideRulePendingCancellation.Provider)}/transaction-override-rules/{overrideRulePendingCancellation.Id}");
                overrideRulePendingCancellation = null;
                isCancelOverrideRuleDialogOpen = false;
                await LoadTransactionOverrideRulesAsync();
            }
            catch (Exception ex)
            {
                overrideRulesErrorMessage = ex.Message;
            }
            finally
            {
                isCancellingOverrideRule = false;
            }
        }

        private async Task NavigateToTransactionCategory(int categoryId)
        {
            if (categoryId <= 0 || categoryId == selectedCategoryId)
            {
                return;
            }

            if (selectedCategoryId.HasValue)
            {
                categoryNavigationBackIds.Add(selectedCategoryId.Value);
            }

            categoryNavigationForwardIds = [];
            await SelectTransactionCategoryCore(categoryId);
        }

        private async Task NavigateBackTransactionCategory()
        {
            if (categoryNavigationBackIds.Count == 0)
            {
                return;
            }

            if (selectedCategoryId.HasValue)
            {
                categoryNavigationForwardIds.Add(selectedCategoryId.Value);
            }

            var previousCategoryId = categoryNavigationBackIds[^1];
            categoryNavigationBackIds.RemoveAt(categoryNavigationBackIds.Count - 1);
            await SelectTransactionCategoryCore(previousCategoryId);
        }

        private async Task NavigateForwardTransactionCategory()
        {
            if (categoryNavigationForwardIds.Count == 0)
            {
                return;
            }

            if (selectedCategoryId.HasValue)
            {
                categoryNavigationBackIds.Add(selectedCategoryId.Value);
            }

            var nextCategoryId = categoryNavigationForwardIds[^1];
            categoryNavigationForwardIds.RemoveAt(categoryNavigationForwardIds.Count - 1);
            await SelectTransactionCategoryCore(nextCategoryId);
        }

        private async Task SelectTransactionCategoryCore(int categoryId)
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

            var transactionAmount = transaction.IsSplitParent
                ? 0m
                : (transaction.MoneyIn ?? 0m) + (transaction.MoneyOut ?? 0m);
            var fee = transaction.ParentTransactionId.HasValue ? 0m : transaction.Fee ?? 0m;

            return transactionAmount + fee;
        }

        private async Task SelectParentTransactionCategory(int parentCategoryId)
        {
            if (parentCategoryId <= 0)
            {
                return;
            }

            await NavigateToTransactionCategory(parentCategoryId);
        }

        private static string GetCategoryRuleSectionLabel(TransactionCategory category)
        {
            return "Rules and categories";
        }

        private static int GetCategoryRuleSectionCount(TransactionCategory category)
        {
            return category.Parents.Count +
                category.Components.Count +
                category.Subcategories.Count +
                GetCategoryRuleRows(category.Rules).Count;
        }

        private static string FormatCategoryRuleLabel(EditableCategoryRuleRow rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionValue) ? null : $"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            var criteria = string.Join(" + ", parts);
            var match = string.IsNullOrWhiteSpace(criteria)
                ? rule.Providers
                : $"{rule.Providers} + {criteria}";
            return string.IsNullOrWhiteSpace(rule.Name) ? match : $"{rule.Name}: {match}";
        }

        private static IReadOnlyList<EditableCategoryRuleRow> GetCategoryRuleRows(IReadOnlyList<SaveTransactionCategoryRuleRequest> rules)
        {
            return rules
                .Select((rule, index) => new
                {
                    Rule = rule,
                    Index = index,
                    Key = CreateCategoryRuleKey(rule.Name, rule.Category, rule.DescriptionValue, rule.DescriptionMatchType)
                })
                .GroupBy(item => item.Key)
                .Select(group =>
                {
                    var first = group.First().Rule;
                    return new EditableCategoryRuleRow(
                        group.Select(item => item.Index).ToList(),
                        FormatRuleProviders(group.Select(item => item.Rule.Provider)),
                        first.Category,
                        first.DescriptionValue,
                        first.DescriptionMatchType,
                        first.Name);
                })
                .ToList();
        }

        private static IReadOnlyList<CategoryRuleRow> GetCategoryRuleRows(IReadOnlyList<TransactionCategoryRule> rules)
        {
            return rules
                .GroupBy(rule => CreateCategoryRuleKey(rule.Name, rule.Category, rule.DescriptionValue, rule.DescriptionMatchType))
                .Select(group =>
                {
                    var first = group.First();
                    return new CategoryRuleRow(
                        FormatRuleProviders(group.Select(rule => rule.Provider)),
                        first.Category,
                        first.DescriptionValue,
                        first.DescriptionMatchType,
                        first.Name);
                })
                .ToList();
        }

        private static CategoryRuleKey CreateCategoryRuleKey(
            string? name,
            string? category,
            string? descriptionValue,
            DescriptionMatchType? descriptionMatchType)
        {
            return new CategoryRuleKey(
                NormalizeCategoryRulePart(name),
                NormalizeCategoryRulePart(category),
                NormalizeCategoryRulePart(descriptionValue),
                descriptionMatchType);
        }

        private static string? NormalizeCategoryRulePart(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim().ToUpperInvariant();
        }

        private static string FormatRuleProviders(IEnumerable<string> providers)
        {
            return string.Join(", ", providers
                .Select(provider => FinancialProviders.Resolve(provider)?.Name ?? provider)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(provider => provider));
        }

        private static IReadOnlyList<MonthFilterOption> BuildMonthFilterOptions(
            DateTime? selectedFromDate,
            DateTime? selectedToDate)
        {
            var months = Enumerable.Range(0, 24)
                .Select(offset => CurrentMonthStart.AddMonths(-offset))
                .ToList();

            var selectedMonth = TryGetMonthRangeKey(selectedFromDate, selectedToDate) is { } selectedKey &&
                TryParseMonthKey(selectedKey, out var month)
                    ? month
                    : (DateTime?)null;

            if (selectedMonth.HasValue &&
                months.All(month => month.Year != selectedMonth.Value.Year || month.Month != selectedMonth.Value.Month))
            {
                months.Add(selectedMonth.Value);
            }

            return months
                .OrderByDescending(month => month)
                .Select(month => new MonthFilterOption(
                    FormatMonthKey(month),
                    month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)))
                .ToList();
        }

        private static void ApplyDateRangeKey(string key, Action<DateTime?, DateTime?> setRange)
        {
            if (key == CustomDateRangeKey)
            {
                return;
            }

            if (!TryParseMonthKey(key, out var month))
            {
                month = CurrentMonthStart;
            }

            setRange(month, GetMonthRangeEnd(month));
        }

        private static string InferDateRangeKey(DateTime? from, DateTime? to)
        {
            return TryGetMonthRangeKey(from, to) ?? CustomDateRangeKey;
        }

        private static string? TryGetMonthRangeKey(DateTime? from, DateTime? to)
        {
            if (!from.HasValue || !to.HasValue)
            {
                return null;
            }

            var monthStart = new DateTime(from.Value.Year, from.Value.Month, 1);
            if (from.Value.Date != monthStart ||
                to.Value.Date != GetMonthRangeEnd(monthStart))
            {
                return null;
            }

            return FormatMonthKey(monthStart);
        }

        private static DateTime GetMonthRangeEnd(DateTime month)
        {
            var monthEnd = new DateTime(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            return month.Year == DateTime.Today.Year && month.Month == DateTime.Today.Month
                ? DateTime.Today
                : monthEnd;
        }

        private static bool TryParseMonthKey(string key, out DateTime month)
        {
            return DateTime.TryParseExact(
                key,
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out month);
        }

        private static bool TryParseQueryDate(string? value, out DateTime date)
        {
            return DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private static string FormatMonthKey(DateTime month)
        {
            return month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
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
            categoryParentId = null;
            categoryName = null;
            categoryIcon = DefaultCategoryIconKey;
            categoryIconSearch = null;
            categoryRules = [];
            componentCategoryIds = [];
            excludedComponentCategoryIds = [];
            ClearCategoryRuleForm();
            categoryActionErrorMessage = null;
            isCategoryDialogOpen = true;
        }

        private void OpenCreateSubcategoryDialog(TransactionCategory parentCategory)
        {
            editingCategoryId = null;
            categoryParentId = parentCategory.Id;
            categoryName = null;
            categoryIcon = DefaultCategoryIconKey;
            categoryIconSearch = null;
            categoryRules = [];
            componentCategoryIds = [];
            excludedComponentCategoryIds = [];
            ClearCategoryRuleForm();
            categoryActionErrorMessage = null;
            isCategoryDialogOpen = true;
        }

        private void OpenEditCategoryDialog(TransactionCategory category)
        {
            editingCategoryId = category.Id;
            categoryParentId = category.ParentCategoryId;
            categoryName = category.Name;
            categoryIcon = string.IsNullOrWhiteSpace(category.Icon) ? DefaultCategoryIconKey : category.Icon;
            categoryIconSearch = null;
            categoryRules = category.Rules
                .Select(rule => new SaveTransactionCategoryRuleRequest(
                    rule.Provider,
                    rule.Category,
                    rule.DescriptionValue,
                    rule.DescriptionMatchType,
                    rule.Name))
                .ToList();
            componentCategoryIds = category.Components
                .Where(component => !component.IsExcluded)
                .Select(component => component.CategoryId)
                .ToList();
            excludedComponentCategoryIds = category.Components
                .Where(component => component.IsExcluded)
                .Select(component => component.CategoryId)
                .ToList();
            ClearCategoryRuleForm();
            categoryActionErrorMessage = null;
            isCategoryDialogOpen = true;
        }

        private void CloseCategoryDialog()
        {
            isCategoryDialogOpen = false;
            isCategoryRuleDialogOpen = false;
            editingCategoryId = null;
            categoryParentId = null;
            categoryIcon = DefaultCategoryIconKey;
            categoryIconSearch = null;
            categoryActionErrorMessage = null;
            componentCategoryIds = [];
            excludedComponentCategoryIds = [];
            ClearCategoryRuleForm();
        }

        private async Task SaveCategoryAsync()
        {
            if (IsSaveCategoryDisabled)
            {
                return;
            }

            isSavingCategory = true;
            categoryActionErrorMessage = null;

            try
            {
                var request = new SaveTransactionCategoryRequest(
                    categoryName?.Trim() ?? string.Empty,
                    categoryRules,
                    componentCategoryIds,
                    excludedComponentCategoryIds,
                    categoryParentId,
                    categoryIcon);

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
            finally
            {
                isSavingCategory = false;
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

        private void OpenCreateCategoryRuleDialog()
        {
            ClearCategoryRuleForm();
            isCategoryRuleDialogOpen = true;
        }

        private void CloseCategoryRuleDialog()
        {
            isCategoryRuleDialogOpen = false;
            ClearCategoryRuleForm();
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

            var wasUpdated = false;
            if (editingCategoryRuleIndex is { } ruleIndex)
            {
                var existingRows = CategoryRuleRows;
                if (ruleIndex >= 0 && ruleIndex < existingRows.Count)
                {
                    var indexes = existingRows[ruleIndex].RuleIndexes
                        .OrderByDescending(index => index)
                        .ToList();
                    var insertIndex = indexes.Min();

                    foreach (var index in indexes)
                    {
                        categoryRules.RemoveAt(index);
                    }

                    categoryRules.InsertRange(insertIndex, rules);
                    wasUpdated = true;
                }
            }

            if (!wasUpdated)
            {
                categoryRules.AddRange(rules);
            }

            isCategoryRuleDialogOpen = false;
            ClearCategoryRuleForm();
        }

        private void EditCategoryRule(int ruleIndex)
        {
            var rows = CategoryRuleRows;
            if (ruleIndex < 0 || ruleIndex >= rows.Count)
            {
                return;
            }

            var rule = rows[ruleIndex];
            editingCategoryRuleIndex = ruleIndex;
            categoryRuleProviders = rule.RuleIndexes
                .Select(index => categoryRules[index].Provider)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            categoryRuleCategory = rule.Category;
            categoryRuleDescription = rule.DescriptionValue;
            categoryRuleDescriptionMatchType = rule.DescriptionMatchType;
            categoryRuleName = rule.Name;
            categoryRuleCategorySearch = null;
            categoryRuleDescriptionSearch = null;
            isCategoryRuleCategoryDropdownOpen = false;
            isCategoryRuleDescriptionDropdownOpen = false;
            isCategoryRuleDialogOpen = true;
        }

        private void AddComponentCategory(int categoryId)
        {
            if (categoryId <= 0 || componentCategoryIds.Contains(categoryId))
            {
                return;
            }

            componentCategoryIds.Add(categoryId);
            excludedComponentCategoryIds.Remove(categoryId);
        }

        private void AddExcludedComponentCategory(int categoryId)
        {
            if (categoryId <= 0 || excludedComponentCategoryIds.Contains(categoryId))
            {
                return;
            }

            excludedComponentCategoryIds.Add(categoryId);
            componentCategoryIds.Remove(categoryId);
        }

        private void RemoveComponentCategory(int categoryId)
        {
            componentCategoryIds.Remove(categoryId);
        }

        private void RemoveExcludedComponentCategory(int categoryId)
        {
            excludedComponentCategoryIds.Remove(categoryId);
        }

        private void RemoveCategoryRule(int ruleIndex)
        {
            var rows = CategoryRuleRows;
            if (ruleIndex < 0 || ruleIndex >= rows.Count)
            {
                return;
            }

            foreach (var index in rows[ruleIndex].RuleIndexes.OrderByDescending(index => index))
            {
                categoryRules.RemoveAt(index);
            }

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
                        $"api/transaction-categories/{SelectedTransactionCategory.Id}/transactions/query",
                        filter);

                selectedCategoryTransactions = result.Transactions
                    .Select(ToInsightTransactionRow)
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
            if (category.Components.Count > 0 || category.Subcategories.Count > 0)
            {
                var included = MatchesCategoryRules(category.Rules, transaction) ||
                    category.Subcategories
                    .Any(subcategory =>
                        transactionCategories.FirstOrDefault(child => child.Id == subcategory.CategoryId) is { } childCategory &&
                        MatchesCategory(childCategory, transaction)) ||
                    category.Components
                    .Where(component => !component.IsExcluded)
                    .Any(component =>
                        transactionCategories.FirstOrDefault(child => child.Id == component.CategoryId) is { } childCategory &&
                        MatchesCategory(childCategory, transaction));

                if (!included)
                {
                    return false;
                }

                return !category.Components
                    .Where(component => component.IsExcluded)
                    .Any(component =>
                    transactionCategories.FirstOrDefault(child => child.Id == component.CategoryId) is { } childCategory &&
                    MatchesCategory(childCategory, transaction));
            }

            return MatchesCategoryRules(category.Rules, transaction);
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

            if (exclusions.Any(rule => MatchesCategoryRuleExclusion(rule, transaction)))
            {
                return false;
            }

            var inclusions = providerRules
                .Where(rule => rule.DescriptionMatchType != DescriptionMatchType.NotContains)
                .ToList();

            if (inclusions.Any(rule => MatchesCategoryRule(rule, transaction)))
            {
                return true;
            }

            return exclusions.Any(rule =>
                !string.IsNullOrWhiteSpace(rule.Category) &&
                RuleCategoryMatches(rule, transaction));
        }

        private static bool MatchesCategoryRuleExclusion(
            TransactionCategoryRule rule,
            InsightTransactionRow transaction)
        {
            return RuleCategoryMatches(rule, transaction) &&
                !string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                transaction.Description.Contains(rule.DescriptionValue.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool RuleCategoryMatches(
            TransactionCategoryRule rule,
            InsightTransactionRow transaction)
        {
            return string.IsNullOrWhiteSpace(rule.Category) ||
                string.Equals(transaction.Category, rule.Category, StringComparison.OrdinalIgnoreCase);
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
                    group => group
                        .GroupBy(transaction => $"{transaction.ProviderKey}:{transaction.AccountNumber}", StringComparer.OrdinalIgnoreCase)
                        .Sum(accountGroup => accountGroup
                            .OrderBy(transaction => transaction.Date)
                            .Last()
                            .Balance ?? 0m));

            if (monthlyValues.Count == 0)
            {
                return [];
            }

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
            var metricTransactions = AggregateTransactions.ToList();
            var monthlyFees = AggregateFeeTransactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(transaction => Math.Abs(transaction.Fee ?? 0m)));
            var monthlyValues = metricTransactions
                .GroupBy(transaction => new DateTime(transaction.Date.Year, transaction.Date.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => selectedGraphType == InsightGraphType.TransactionVolume
                        ? group.Count()
                        : (group.Sum(transaction =>
                               Math.Abs(transaction.MoneyIn ?? 0m) +
                               Math.Abs(transaction.MoneyOut ?? 0m)) +
                           monthlyFees.GetValueOrDefault(group.Key)) / group.Count());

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
                    group => group.Sum(transaction => Math.Abs(transaction.MoneyOut ?? 0m)));
            foreach (var feeGroup in AggregateFeeTransactions.GroupBy(transaction => transaction.Date.Date))
            {
                dailyValues[feeGroup.Key] = dailyValues.GetValueOrDefault(feeGroup.Key) +
                    feeGroup.Sum(transaction => Math.Abs(transaction.Fee ?? 0m));
            }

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

        private bool MatchesCategoryListSearch(TransactionCategory category)
        {
            var search = Clean(categoryListSearch);
            return search == null ||
                category.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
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
                var account = accountOptions.FirstOrDefault(item =>
                    string.Equals(GetAccountKey(item), selectedAccounts[0], StringComparison.OrdinalIgnoreCase));
                return account is null ? selectedAccounts[0] : FormatAccountOption(account);
            }

            return $"{selectedAccounts.Count} accounts";
        }

        private static string FormatSelectedProviders(IReadOnlyList<string> providers)
        {
            return providers.Count switch
            {
                0 => "Select banks",
                1 => FinancialProviders.Resolve(providers[0])?.DisplayName ?? providers[0],
                _ => $"{providers.Count} banks"
            };
        }

        private static string GetAccountKey(ZInAccount account)
        {
            return $"{account.Provider}:{account.AccountNumber}";
        }

        private static string FormatAccountOption(ZInAccount account)
        {
            var provider = FinancialProviders.Resolve(account.Provider)?.Name ?? account.Provider;
            return $"{provider} - {account.AccountNumber} - {account.AccountType}";
        }

        private static IReadOnlyList<TransactionSummary> MergeSummaries(
            IReadOnlyList<TransactionSummary> source)
        {
            return source
                .GroupBy(summary => summary.Name, StringComparer.OrdinalIgnoreCase)
                .Select(group => new TransactionSummary(
                    group.First().Name,
                    group.Sum(summary => summary.Total),
                    group.SelectMany(summary => summary.Items)
                        .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                        .Select(itemGroup => new TransactionSummaryItem(
                            itemGroup.First().Name,
                            itemGroup.Sum(item => item.Amount)))
                        .Where(item => item.Amount != 0m)
                        .OrderByDescending(item => Math.Abs(item.Amount))
                        .ThenBy(item => item.Name)
                        .ToList()))
                .OrderBy(summary => summary.Name switch
                {
                    "Money in" => 0,
                    "Money out" => 1,
                    "Fees" => 2,
                    "Net movement" => 3,
                    _ => 4
                })
                .ThenBy(summary => summary.Name)
                .ToList();
        }

        private static IReadOnlyList<TransactionSummary> BuildTransactionSummaries(
            IReadOnlyList<InsightTransactionRow> source)
        {
            var reportableTransactions = source
                .Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer)
                .ToList();
            var matchedSplitParentIds = source
                .Where(transaction =>
                    transaction.IsMatchedInternalTransfer &&
                    transaction.ParentTransactionId.HasValue)
                .Select(transaction => transaction.ParentTransactionId!.Value)
                .ToHashSet();
            var feeTransactions = source
                .Where(transaction =>
                    !transaction.ParentTransactionId.HasValue &&
                    !transaction.IsMatchedInternalTransfer &&
                    !matchedSplitParentIds.Contains(transaction.Id))
                .ToList();

            var moneyIn = BuildTransactionSummary(
                "Money in",
                reportableTransactions,
                transaction => transaction.MoneyIn ?? 0m);
            var moneyOut = BuildTransactionSummary(
                "Money out",
                reportableTransactions,
                transaction => transaction.MoneyOut ?? 0m);
            var fees = BuildTransactionSummary(
                "Fees",
                feeTransactions,
                transaction => transaction.Fee ?? 0m);
            var netAmounts = reportableTransactions
                .Select(transaction => new
                {
                    transaction.Category,
                    Amount = (transaction.MoneyIn ?? 0m) - (transaction.MoneyOut ?? 0m)
                })
                .Concat(feeTransactions.Select(transaction => new
                {
                    transaction.Category,
                    Amount = -(transaction.Fee ?? 0m)
                }));
            var netItems = netAmounts
                .GroupBy(item => item.Category)
                .Select(group => new TransactionSummaryItem(group.Key, group.Sum(item => item.Amount)))
                .Where(item => item.Amount != 0m)
                .OrderByDescending(item => Math.Abs(item.Amount))
                .ThenBy(item => item.Name)
                .ToList();
            var netMovement = new TransactionSummary(
                "Net movement",
                netItems.Sum(item => item.Amount),
                netItems);

            return [moneyIn, moneyOut, fees, netMovement];
        }

        private static TransactionSummary BuildTransactionSummary(
            string name,
            IEnumerable<InsightTransactionRow> source,
            Func<InsightTransactionRow, decimal> amountSelector)
        {
            var items = source
                .GroupBy(transaction => transaction.Category)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(amountSelector)))
                .Where(item => item.Amount != 0m)
                .OrderByDescending(item => Math.Abs(item.Amount))
                .ThenBy(item => item.Name)
                .ToList();

            return new TransactionSummary(name, items.Sum(item => item.Amount), items);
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

        private static string FormatProviderName(string provider)
        {
            return FinancialProviders.Resolve(provider)?.Name ?? provider;
        }

        private static InsightTransactionRow ToInsightTransactionRow(ZInTransaction transaction)
        {
            var provider = FinancialProviders.Resolve(transaction.Provider)?.Name ?? transaction.Provider;
            var providerKey = FinancialProviders.Resolve(transaction.Provider)?.Key ?? transaction.Provider;
            var isMatchedCrossBankTransfer = transaction.IsMatchedCrossBankTransfer;

            return new InsightTransactionRow(
                provider,
                providerKey,
                transaction.Id,
                transaction.AccountNumber,
                transaction.Date,
                transaction.Description,
                transaction.OriginalDescription,
                transaction.DescriptionOverride,
                transaction.DescriptionOverrideChangedAtUtc,
                transaction.NameOverride,
                transaction.Category,
                transaction.OriginalCategory,
                transaction.CategoryOverride,
                transaction.CategoryOverrideChangedAtUtc,
                transaction.ImportSource ?? string.Empty,
                transaction.MoneyIn,
                transaction.MoneyOut,
                transaction.Fee,
                transaction.Balance,
                transaction.IsMatchedInternalTransfer,
                isMatchedCrossBankTransfer,
                transaction.ParentTransactionId,
                transaction.IsSplitParent);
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
            Overrides,
            NamedTransactions,
            Transfers,
            Breakdown
        }

        private enum TransferWorkspaceView
        {
            System,
            UserRules
        }

        private enum OverrideRuleSortColumn
        {
            Provider,
            Description,
            Category,
            OverrideCategory,
            Created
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
                .Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.MoneyIn ?? 0m);

            public decimal MoneyOutTotal => Transactions
                .Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.MoneyOut ?? 0m);

            public decimal FeeTotal => Transactions
                .Where(transaction =>
                    !transaction.ParentTransactionId.HasValue &&
                    !transaction.IsMatchedInternalTransfer)
                .Sum(transaction => transaction.Fee ?? 0m);
        }

        private sealed record EditableCategoryRuleRow(
            IReadOnlyList<int> RuleIndexes,
            string Providers,
            string? Category,
            string? DescriptionValue,
            DescriptionMatchType? DescriptionMatchType,
            string? Name);

        private sealed record CategoryRuleRow(
            string Providers,
            string? Category,
            string? DescriptionValue,
            DescriptionMatchType? DescriptionMatchType,
            string? Name);

        private sealed record CategoryRuleKey(
            string? Name,
            string? Category,
            string? DescriptionValue,
            DescriptionMatchType? DescriptionMatchType);

        private sealed record MonthFilterOption(string Key, string Label);

        private sealed record InsightTransactionRow(
            string Provider,
            string ProviderKey,
            int Id,
            string AccountNumber,
            DateTime Date,
            string Description,
            string OriginalDescription,
            string? DescriptionOverride,
            DateTime? DescriptionOverrideChangedAtUtc,
            string? NameOverride,
            string Category,
            string OriginalCategory,
            string? CategoryOverride,
            DateTime? CategoryOverrideChangedAtUtc,
            string ImportSource,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee,
            decimal? Balance,
            bool IsMatchedInternalTransfer,
            bool IsMatchedCrossBankTransfer,
            int? ParentTransactionId,
            bool IsSplitParent)
        {
            public bool HasDescriptionOverride => !string.IsNullOrWhiteSpace(DescriptionOverride);

            public bool HasNameOverride => !string.IsNullOrWhiteSpace(NameOverride);

            public bool HasCategoryOverride => !string.IsNullOrWhiteSpace(CategoryOverride);

            public bool IsReportable => !IsSplitParent;
        }

        private sealed record TransactionReference(
            string Provider,
            int TransactionId,
            DateTime Date);

        private enum CategoryWorkspaceView
        {
            DerivedCategories,
            TransactionCategories
        }

        private sealed class TransactionSplitChildEditor
        {
            public TransactionSplitChildEditor(string description, decimal amount, string category)
            {
                Description = description;
                Amount = amount;
                Category = category;
            }

            public string Description { get; set; }

            public decimal? Amount { get; set; }

            public string Category { get; set; }

            public string? CategorySearch { get; set; }

            public bool IsCategoryDropdownOpen { get; set; }
        }
    }
}
