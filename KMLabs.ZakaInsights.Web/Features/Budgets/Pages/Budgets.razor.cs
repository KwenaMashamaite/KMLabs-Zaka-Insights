using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Rules;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Features.Budgets.Pages
{
    public partial class Budgets : IAsyncDisposable
    {
        private const string EmptyValue = "";
        private const string CapitecProvider = "Capitec";
        private const string DiscoveryProvider = "Discovery";
        private const string DefaultBudgetIconKey = "budget";
        private const string UnallocatedSystemBudgetName = "Unallocated transactions";
        private const string LegacyUnallocatedSystemBudgetName = "Unallocated spend";
        private const string IncomeSystemBudgetName = "Other Income";
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private static readonly IReadOnlyList<BudgetIconOption> BudgetIconOptions =
        [
            new("budget", "Budget", Icons.Material.Rounded.AccountBalanceWallet),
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
            new("support", "Support", Icons.Material.Rounded.Favorite),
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

        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> salaryBreakdownChartOptions = ZakaApexChartOptions.Currency<BudgetBreakdownItem>();
        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> budgetBreakdownChartOptions = ZakaApexChartOptions.Currency<BudgetBreakdownItem>();
        private readonly ApexCharts.ApexChartOptions<DailySpendPoint> dailySpendChartOptions = ZakaApexChartOptions.Currency<DailySpendPoint>();
        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> salaryBreakdownPieOptions = ZakaApexChartOptions.CurrencyPie<BudgetBreakdownItem>(useLegend: false);
        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> salaryBreakdownPieLegendOptions = ZakaApexChartOptions.CurrencyPie<BudgetBreakdownItem>(useLegend: true);
        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> budgetBreakdownPieOptions = ZakaApexChartOptions.CurrencyPie<BudgetBreakdownItem>(useLegend: false);
        private readonly ApexCharts.ApexChartOptions<BudgetBreakdownItem> budgetBreakdownPieLegendOptions = ZakaApexChartOptions.CurrencyPie<BudgetBreakdownItem>(useLegend: true);
        private readonly ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> recurringHistoryBarChartOptions = CreateRecurringHistoryChartOptions();
        private readonly ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> recurringHistoryTrendChartOptions = CreateRecurringHistoryTrendChartOptions();
        private readonly ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> recurringHistoryBudgetVsActualChartOptions = CreateRecurringHistoryBudgetVsActualChartOptions();

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        [Parameter]
        [SupplyParameterFromQuery(Name = "budgetPeriodId")]
        public int? InitialBudgetPeriodId { get; set; }

        [Parameter]
        [SupplyParameterFromQuery(Name = "budgetItemId")]
        public int? InitialBudgetItemId { get; set; }

        /// <summary>Gets the exact month supplied by a trusted record navigation link.</summary>
        [SupplyParameterFromQuery(Name = "linkedBudgetMonth")]
        public string? LinkedBudgetMonth { get; set; }

        private IReadOnlyList<BudgetItem> budgets = [];
        private IReadOnlyList<BudgetItem> recurringBudgetHistoryItems = [];
        private IReadOnlyList<BudgetPeriodOption> salaries = [];
        private Budget? selectedPeriod;
        private CancellationTokenSource? periodLoad;
        private CancellationTokenSource? itemContentLoad;
        private int? requestedContentItemId;
        private bool requestedHistory;
        private int? transactionItemId;
        private IReadOnlyList<BudgetRuleOptions> ruleOptions = [];
        private IReadOnlyList<TransactionCategory> transactionCategories = [];
        private IReadOnlyList<BudgetTransaction> budgetTransactions = [];
        private int? selectedBudgetItemId;
        private bool applyNavigationTarget = true;
        private int? editingBudgetPeriodId;
        private int? editingBudgetRuleIndex;
        private List<int> editingBudgetRuleIndexes = [];
        private int? editingBudgetItemId;
        private int? selectedTransactionCategoryId;
        private string? selectedSalaryKey;
        private string? budgetListSearch;
        private string? budgetName;
        private string budgetIcon = DefaultBudgetIconKey;
        private string? budgetIconSearch;
        private decimal? budgetAmount;
        private decimal? budgetPercentage;
        private BudgetAmountEntryMode budgetAmountEntryMode = BudgetAmountEntryMode.Amount;
        private DateTime? budgetFromDate = DateTime.Today.AddDays(1 - DateTime.Today.Day);
        private DateTime? budgetToDate = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1).AddDays(-1);
        private bool budgetIsRecurring;
        private bool budgetIsMinimumAmount;
        private decimal? salaryAmount;
        private int? salaryPayDay = DateTime.Today.Day;
        private bool hasRecurringBudgetGap;
        private List<RecurringItemDraft> recurringItemDrafts = [];

        private sealed class RecurringItemDraft(RecurringBudgetItemProposal item)
        {
            public RecurringBudgetItemProposal Item { get; } = item;
            public bool Selected { get; set; } = true;
            public decimal? Amount { get; set; } = item.Amount;
        }

        private decimal RecurringAllocationTotal => recurringItemDrafts
            .Where(draft => draft.Selected && (!draft.Item.ParentItemId.HasValue ||
                !recurringItemDrafts.Any(parent => parent.Selected && parent.Item.Id == draft.Item.ParentItemId.Value)))
            .Sum(draft => draft.Amount ?? 0m);

        private string? RecurringAllocationError
        {
            get
            {
                var selected = recurringItemDrafts.Where(draft => draft.Selected).ToList();
                if (selected.Any(draft => draft.Amount is null or <= 0m ||
                    decimal.Round(draft.Amount.Value, 2) != draft.Amount.Value))
                {
                    return "Enter a positive amount with up to two decimal places for each selected item.";
                }

                if (selected.Any(parent => selected.Where(child => child.Item.ParentItemId == parent.Item.Id)
                    .Sum(child => child.Amount ?? 0m) > (parent.Amount ?? 0m)))
                {
                    return "Included items cannot exceed their parent budget item amount.";
                }

                return RecurringAllocationTotal > (salaryAmount ?? 0m)
                    ? "The recurring items exceed your budget. Choose fewer items or adjust their amounts."
                    : null;
            }
        }
        private DateTime? salaryFromMonth = DateTime.Today.AddDays(1 - DateTime.Today.Day);
        private DateTime? salaryToMonth = DateTime.Today.AddDays(1 - DateTime.Today.Day);
        private HashSet<string> ruleProviders = new(StringComparer.OrdinalIgnoreCase);
        private string? ruleCategory;
        private string? ruleDescription;
        private string? ruleName;
        private DescriptionMatchType? ruleDescriptionMatchType;
        private string? categorySearch;
        private string? descriptionSearch;
        private List<CreateBudgetRuleRequest> budgetRules = [];
        private List<int> componentBudgetIds = [];
        private List<int> excludedComponentBudgetItemIds = [];
        private bool isLoading;
        private bool isLoadingBudgetPeriod;
        private bool isLoadingTransactions;
        private bool isSavingBudget;
        private bool isSavingSalary;
        private bool isLoadingSalarySetup;
        private bool isLoadingRecurringBudgetHistory;
        private bool isLoadingBudgetFormOptions;
        private bool isDeletingBudget;
        private bool isFinalizingBudget;
        private bool isDeletingBudgetPeriod;
        private Budget? budgetPeriodToDelete;
        private bool isBudgetDialogOpen;
        private bool isSalaryDialogOpen;
        private bool isSalaryConfirmationOpen;
        private bool isDeleteBudgetDialogOpen;
        private bool isFinalizeBudgetDialogOpen;
        private bool isBudgetRuleDialogOpen;
        private bool wasBudgetDialogOpen;
        private bool isCategoryDropdownOpen;
        private bool isDescriptionDropdownOpen;
        private bool showBudgetRules = true;
        private string? errorMessage;
        private string? actionErrorMessage;
        private string? recurringBudgetHistoryKey;
        private bool ruleOptionsLoaded;
        private bool transactionCategoriesLoaded;
        private BudgetWorkspaceView budgetWorkspaceView = BudgetWorkspaceView.BudgetItems;
        private BudgetDetailView budgetDetailView = BudgetDetailView.Transactions;
        private SalaryBreakdownChartType salaryBreakdownChartType = SalaryBreakdownChartType.Bar;
        private BudgetBreakdownChartView budgetBreakdownChartView = BudgetBreakdownChartView.BudgetedSpend;
        private BudgetItemBreakdownChartView selectedBudgetBreakdownChartView = BudgetItemBreakdownChartView.Pie;
        private DailySpendChartView dailySpendChartView = DailySpendChartView.Bar;
        private string dailySpendBreakdown = EmptyValue;
        private RecurringHistoryView recurringHistoryView = RecurringHistoryView.Table;
        private int budgetChartRenderVersion;

        private bool IsAnyDialogOpen =>
            isBudgetDialogOpen ||
            isBudgetRuleDialogOpen ||
            isSalaryDialogOpen ||
            isSalaryConfirmationOpen ||
            isDeleteBudgetDialogOpen ||
            isFinalizeBudgetDialogOpen ||
            budgetPeriodToDelete != null;

        private IReadOnlyList<BudgetItem> BudgetMonthBudgets => SelectedSalary == null
            ? []
            : budgets
                .Where(budget => budget.BudgetId == SelectedSalary.Id && budget.BudgetMonth == SelectedSalary.Month)
                .OrderBy(budget => budget.IsSystemGenerated)
                .ThenBy(budget => budget.IsComponent)
                .ThenBy(budget => budget.Name)
                .ToList();

        private IReadOnlyList<BudgetItem> FilteredBudgets => BudgetMonthBudgets
            .Where(budget => !budget.IsComponent)
            .ToList();

        private IReadOnlyList<BudgetItem> VisibleBudgets => BudgetMonthBudgets
            .Where(budget => !budget.IsComponent)
            .Where(MatchesBudgetListSearch)
            .ToList();

        private BudgetItem? SelectedBudget =>
            BudgetMonthBudgets.FirstOrDefault(budget => budget.Id == selectedBudgetItemId) ??
            VisibleBudgets.FirstOrDefault();

        private Budget? SelectedSalary =>
            selectedPeriod != null && GetSalaryKey(selectedPeriod.Id, selectedPeriod.Month) == selectedSalaryKey
                ? selectedPeriod
                : null;

        private BudgetItem? SelectedUnbudgetedBudget => FilteredBudgets.FirstOrDefault(IsUnallocatedSystemBudget);

        private IReadOnlyList<BudgetRuleDisplayRow> SelectedBudgetRuleRows =>
            SelectedBudget == null ? [] : GetBudgetRuleRows(SelectedBudget.Rules);

        private IReadOnlyList<BudgetRecurringHistoryRow> SelectedRecurringBudgetHistory
        {
            get
            {
                if (SelectedBudget is not { IsRecurring: true } selectedBudget)
                {
                    return [];
                }

                return recurringBudgetHistoryItems
                    .Where(budget => budget.IsRecurring)
                    .Where(budget => budget.BudgetMonth.HasValue)
                    .Where(budget => budget.IsComponent == selectedBudget.IsComponent)
                    .Where(budget => string.Equals(
                        budget.Name,
                        selectedBudget.Name,
                        StringComparison.OrdinalIgnoreCase))
                    .Where(budget => string.Equals(
                        budget.ParentBudgetItemName,
                        selectedBudget.ParentBudgetItemName,
                        StringComparison.OrdinalIgnoreCase))
                    .GroupBy(budget => new DateTime(
                        budget.BudgetMonth!.Value.Year,
                        budget.BudgetMonth.Value.Month,
                        1))
                    .Select(group => new BudgetRecurringHistoryRow(
                        group.Key,
                        group.Sum(budget => budget.Amount),
                        group.Sum(budget => budget.SpentAmount)))
                    .OrderByDescending(item => item.Month)
                    .ToList();
            }
        }

        private decimal SelectedRecurringBudgetHistoryTotal => SelectedRecurringBudgetHistory
            .Sum(item => item.SpentAmount);

        private decimal SelectedRecurringBudgetHistoryAverage => SelectedRecurringBudgetHistory.Count == 0
            ? 0m
            : SelectedRecurringBudgetHistoryTotal / SelectedRecurringBudgetHistory.Count;

        private IReadOnlyList<BudgetRecurringHistoryRow> SelectedRecurringBudgetHistoryForChart => SelectedRecurringBudgetHistory
            .OrderBy(item => item.Month)
            .ToList();

        private IReadOnlyList<BudgetRuleDisplayRow> BudgetDialogRuleRows => GetBudgetRuleRows(budgetRules);

        private decimal SelectedSalaryBudgetedAmount => SelectedSalary == null
            ? 0m
            : Math.Max(0m, SelectedSalary.Amount - SelectedSalary.AvailableAmount);

        private decimal SelectedUnbudgetedSpentAmount => SelectedUnbudgetedBudget?.SpentAmount ?? 0m;

        private decimal ResolvedBudgetAmount => budgetAmountEntryMode switch
        {
            BudgetAmountEntryMode.Percentage when SelectedSalary != null && budgetPercentage.HasValue =>
                Math.Round(SelectedSalary.AvailableAmount * budgetPercentage.Value / 100m, 2, MidpointRounding.AwayFromZero),
            _ => budgetAmount ?? 0m
        };

        private decimal SelectedSalaryRemainingAmount => SelectedSalary == null
            ? 0m
            : Math.Max(0m, SelectedSalary.Amount - SelectedSalaryBudgetedAmount - SelectedUnbudgetedSpentAmount);

        private int SelectedUnbudgetedTransactionCount => SelectedUnbudgetedBudget?.TransactionCount ?? 0;

        private decimal SelectedTotalBudgetSpend => FilteredBudgets
            .Where(budget => !IsIncomeSystemBudget(budget))
            .Sum(budget => budget.SpentAmount);

        private string BudgetDialogTitle => editingBudgetItemId.HasValue ? "Edit budget item" : "New budget item";

        private string BudgetSaveButtonText => editingBudgetItemId.HasValue ? "Update budget item" : "Create budget item";

        private string SalarySummaryTitle => SelectedSalary == null
            ? "No salary added"
            : FormatMonth(SelectedSalary.Month);

        private string SalarySummaryDetail => SelectedSalary == null
            ? "Add salary coverage for the months you want to budget. ZakaInsights will use the salary that covers the active pay period."
            : $"{FormatDate(SelectedSalary.PeriodStartDate)} to {FormatDate(SelectedSalary.PeriodEndDate)}. Pay day: {SelectedSalary.PayDay}";

        private static string GetBudgetPeriodSummaryRange(Budget budget)
        {
            return $"{FormatDate(budget.PeriodStartDate)} – {FormatDate(budget.PeriodEndDate)}";
        }

        private string GetBudgetAllocationPanelClass(Budget budget)
        {
            if (SelectedSalaryBudgetedAmount > budget.Amount)
            {
                return "budget-period-summary-item budget-period-allocation budget-allocation-over";
            }

            return budget.Amount > 0m &&
                SelectedSalaryRemainingAmount / budget.Amount * 100m < 25m
                    ? "budget-period-summary-item budget-period-allocation budget-allocation-low"
                    : "budget-period-summary-item budget-period-allocation";
        }

        private string SalaryDialogTitle => editingBudgetPeriodId.HasValue ? "Edit budget period" : "New budget period";

        private string SalarySaveButtonText => editingBudgetPeriodId.HasValue ? "Update budget period" : "Continue";

        private bool CanEditSelectedSalary => SelectedSalary is { IsCommitted: false };

        private bool IsSelectedBudgetFinalized => SelectedSalary is { IsFinalized: true };

        private bool CanFinalizeSelectedBudget =>
            SelectedSalary is { IsFinalized: false } salary &&
            salary.PeriodEndDate.Date < DateTime.Today;

        private bool IsAddRuleDisabled =>
            ruleProviders.Count == 0 ||
            (string.IsNullOrWhiteSpace(ruleCategory) &&
                string.IsNullOrWhiteSpace(ruleDescription)) ||
            (!string.IsNullOrWhiteSpace(ruleDescription) &&
                !ruleDescriptionMatchType.HasValue);

        private bool IsSaveBudgetDisabled =>
            isLoading ||
            isSavingBudget ||
            string.IsNullOrWhiteSpace(budgetName) ||
            ResolvedBudgetAmount <= 0m ||
            (budgetAmountEntryMode == BudgetAmountEntryMode.Percentage &&
                (budgetPercentage is null or <= 0m or > 100m)) ||
            SelectedSalary == null ||
            (!selectedTransactionCategoryId.HasValue &&
                budgetRules.Count == 0 &&
                componentBudgetIds.Count == 0 &&
                excludedComponentBudgetItemIds.Count == 0) ||
            SelectedComponentBudgetTotal > ResolvedBudgetAmount;

        private bool IsSaveSalaryDisabled =>
            isSavingSalary || isLoadingSalarySetup ||
            salaryAmount is null or <= 0m ||
            salaryPayDay is null or < 1 or > 31 ||
            !salaryFromMonth.HasValue ||
            !salaryToMonth.HasValue ||
            (!editingBudgetPeriodId.HasValue && RecurringAllocationError != null);

        private IReadOnlyList<string> CategoryOptions => ruleOptions
            .Where(option => ruleProviders.Contains(option.Provider))
            .SelectMany(option => option.Categories)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category)
            .ToList();

        private IReadOnlyList<string> DescriptionOptions => ruleOptions
            .Where(option => ruleProviders.Contains(option.Provider))
            .SelectMany(option =>
                string.IsNullOrWhiteSpace(ruleCategory)
                    ? option.Descriptions
                    : option.DescriptionsByCategory
                        .Where(group => string.Equals(group.Category, ruleCategory, StringComparison.OrdinalIgnoreCase))
                        .SelectMany(group => group.Descriptions))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(description => description)
            .ToList();

        private IReadOnlyList<string> FilteredCategoryOptions => FilterOptions(CategoryOptions, categorySearch).ToList();

        private IReadOnlyList<string> FilteredDescriptionOptions => FilterOptions(DescriptionOptions, descriptionSearch).ToList();

        private bool IsDescriptionExactMatch => ruleDescriptionMatchType == DescriptionMatchType.Equals;

        private IReadOnlyList<BudgetIconOption> FilteredBudgetIconOptions => FilterIconOptions(
            BudgetIconOptions,
            budgetIconSearch);

        private IReadOnlyList<BudgetItem> ComponentBudgetOptions
        {
            get
            {
                if (SelectedSalary == null)
                {
                    return [];
                }

                var currentId = editingBudgetItemId;
                return budgets
                    .Where(budget => !budget.IsSystemGenerated)
                    .Where(budget => !currentId.HasValue || budget.Id != currentId.Value)
                    .Where(budget => !budget.Components.Any(component => !component.IsExcluded))
                    .Where(budget => budget.BudgetId == SelectedSalary.Id && budget.BudgetMonth == SelectedSalary.Month)
                    .Where(budget => budget.FromDate >= budgetFromDate && budget.ToDate <= budgetToDate)
                    .OrderBy(budget => budget.Name)
                    .ToList();
            }
        }

        private decimal SelectedComponentBudgetTotal => budgets
            .Where(budget => componentBudgetIds.Contains(budget.Id))
            .Sum(budget => budget.Amount);

        private string BudgetDetailViewTitle => budgetDetailView switch
        {
            BudgetDetailView.DailySpend => "Daily spend",
            BudgetDetailView.Breakdown => "Budget item breakdown",
            BudgetDetailView.SpendingHistory => "Spending history",
            _ => "Contributing transactions"
        };

        private int BudgetDetailViewCount => budgetDetailView switch
        {
            BudgetDetailView.DailySpend => DailySpendTransactions.Count,
            BudgetDetailView.SpendingHistory => SelectedRecurringBudgetHistory.Count,
            _ => budgetTransactions.Count
        };

        private bool CanViewRecurringBudgetHistory =>
            SelectedBudget?.IsRecurring == true;

        private string BudgetDetailContextLabel => SelectedBudget?.IsComponent == true
            ? "Selected child budget item"
            : "Selected budget item";

        private string BudgetDetailMetaLabel => SelectedBudget == null
            ? string.Empty
            : SelectedBudget.IsComponent && !string.IsNullOrWhiteSpace(SelectedBudget.ParentBudgetItemName)
                ? $"{GetBudgetPeriodLabel(SelectedBudget)} - child of {SelectedBudget.ParentBudgetItemName} - {GetBudgetBasisLabel(SelectedBudget)}"
                : $"{GetBudgetPeriodLabel(SelectedBudget)} - {GetBudgetBasisLabel(SelectedBudget)}";

        private IReadOnlyList<string> DailySpendBreakdownOptions => SelectedBudgetBreakdownItems
            .Select(item => item.Name)
            .ToList();

        private IReadOnlyList<BudgetTransaction> DailySpendTransactions => string.IsNullOrWhiteSpace(dailySpendBreakdown)
            ? budgetTransactions
            : budgetTransactions
                .Where(transaction => string.Equals(
                    GetBudgetTransactionBreakdownName(transaction),
                    dailySpendBreakdown,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

        private IReadOnlyList<DailySpendPoint> DailySpendPoints => DailySpendTransactions
            .GroupBy(transaction => transaction.Date.Date)
            .Select(group => new DailySpendPoint(
                group.Key,
                group.Sum(transaction => transaction.Amount)))
            .OrderBy(point => point.Date)
            .ToList();

        private decimal MaxDailySpend => DailySpendPoints.Count == 0
            ? 0m
            : DailySpendPoints.Max(point => point.Amount);

        private IReadOnlyList<decimal> DailySpendAxisTicks => MaxDailySpend <= 0m
            ? [0m]
            : [MaxDailySpend, MaxDailySpend / 2m, 0m];

        private string GetDailySpendChartMinWidth()
        {
            return $"{Math.Max(620, DailySpendPoints.Count * 42)}px";
        }

        private string GetRecurringHistoryChartMinWidth()
        {
            return $"{Math.Max(620, SelectedRecurringBudgetHistory.Count * 90)}px";
        }

        private static string GetBudgetBreakdownChartMinWidth(IReadOnlyCollection<BudgetBreakdownItem> items)
        {
            return $"{Math.Max(620, items.Count * 72)}px";
        }

        private static ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> CreateRecurringHistoryChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<BudgetRecurringHistoryRow>();
            options.Chart = new ApexCharts.Chart
            {
                Toolbar = new ApexCharts.Toolbar
                {
                    Show = false
                }
            };
            options.Xaxis = new ApexCharts.XAxis
            {
                Title = new ApexCharts.AxisTitle
                {
                    Text = "Period"
                }
            };
            options.Yaxis =
            [
                new ApexCharts.YAxis
                {
                    Title = new ApexCharts.AxisTitle
                    {
                        Text = "Spent (R)"
                    }
                }
            ];

            return options;
        }

        private static ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> CreateRecurringHistoryTrendChartOptions()
        {
            var options = CreateRecurringHistoryChartOptions();
            options.Stroke = new ApexCharts.Stroke
            {
                Curve = ApexCharts.Curve.Smooth,
                Width = 3
            };
            options.Markers = new ApexCharts.Markers
            {
                Size = 4
            };

            return options;
        }

        private static ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> CreateRecurringHistoryBudgetVsActualChartOptions()
        {
            var options = CreateRecurringHistoryTrendChartOptions();
            options.Colors = ["#38bdf8", "#f59e0b"];
            options.Legend = new ApexCharts.Legend
            {
                Show = true,
                Position = ApexCharts.LegendPosition.Bottom
            };
            options.Yaxis =
            [
                new ApexCharts.YAxis
                {
                    Title = new ApexCharts.AxisTitle
                    {
                        Text = "Amount (R)"
                    }
                }
            ];

            return options;
        }

        private ApexCharts.ApexChartOptions<BudgetRecurringHistoryRow> GetRecurringHistoryChartOptions()
        {
            return recurringHistoryView switch
            {
                RecurringHistoryView.Trend => recurringHistoryTrendChartOptions,
                RecurringHistoryView.BudgetVsActual => recurringHistoryBudgetVsActualChartOptions,
                _ => recurringHistoryBarChartOptions
            };
        }

        private ApexCharts.SeriesType GetRecurringHistoryChartSeriesType()
        {
            return recurringHistoryView == RecurringHistoryView.Trend
                ? ApexCharts.SeriesType.Line
                : ApexCharts.SeriesType.Bar;
        }

        private IReadOnlyList<BudgetBreakdownItem> SelectedBudgetBreakdownItems
        {
            get
            {
                return budgetTransactions
                    .GroupBy(GetBudgetTransactionBreakdownName, StringComparer.OrdinalIgnoreCase)
                    .Where(group => !string.IsNullOrWhiteSpace(group.Key))
                    .Select(group => CreateBudgetBreakdownItem(group.Key, group))
                    .Where(item => item.Amount > 0m)
                    .OrderByDescending(item => item.Amount)
                    .ThenBy(item => item.Name)
                    .ToList();
            }
        }

        private static BudgetBreakdownItem CreateBudgetBreakdownItem(
            string name,
            IEnumerable<BudgetTransaction> transactions)
        {
            var matchingTransactions = transactions.ToList();
            var amount = matchingTransactions.Sum(transaction => transaction.Amount);
            return new BudgetBreakdownItem(name, amount, amount, matchingTransactions.Count, false);
        }

        private static string GetBudgetTransactionBreakdownName(BudgetTransaction transaction)
        {
            if (!string.IsNullOrWhiteSpace(transaction.Name))
            {
                return transaction.Name.Trim();
            }

            return transaction.Category.Trim();
        }

        private decimal SelectedBudgetBreakdownTotal => SelectedBudgetBreakdownItems.Sum(item => item.Amount);

        private decimal MaxSelectedBudgetBreakdownAmount => SelectedBudgetBreakdownItems.Count == 0
            ? 0m
            : SelectedBudgetBreakdownItems.Max(item => item.Amount);

        private IReadOnlyList<BudgetBreakdownItem> BudgetBreakdownItems
        {
            get
            {
                if (SelectedSalary == null)
                {
                    return [];
                }

                return FilteredBudgets
                    .Where(budget => !budget.IsSystemGenerated)
                    .Select(budget => new BudgetBreakdownItem(
                        budget.Name, budget.Amount, budget.SpentAmount, budget.TransactionCount, false))
                    .Where(item => item.Amount > 0m)
                    .OrderByDescending(item => item.Amount)
                    .ThenBy(item => item.Name)
                    .ToList();
            }
        }

        private IReadOnlyList<BudgetBreakdownItem> BudgetExpectationItems => SelectedSalary == null
            ? []
            : FilteredBudgets
                .Where(budget => !IsIncomeSystemBudget(budget))
                .Where(budget => !IsUnallocatedSystemBudget(budget) || budget.TransactionCount > 0)
                .Select(budget => new BudgetBreakdownItem(budget.Name,
                    budget.IsSystemGenerated ? 0m : budget.Amount, budget.SpentAmount,
                    budget.TransactionCount, budget.IsSystemGenerated))
                .Where(item => item.Amount > 0m || item.SpentAmount > 0m)
                .OrderByDescending(item => item.SpentAmount)
                .ThenBy(item => item.Name)
                .ToList();

        private IReadOnlyList<BudgetBreakdownItem> ActualBudgetBreakdownItems
        {
            get
            {
                if (SelectedSalary == null)
                {
                    return [];
                }

                return FilteredBudgets
                    .Where(budget => !IsIncomeSystemBudget(budget))
                    .Where(budget => !IsUnallocatedSystemBudget(budget) || budget.TransactionCount > 0)
                    .Select(budget => new BudgetBreakdownItem(
                        budget.Name,
                        budget.SpentAmount,
                        budget.SpentAmount,
                        budget.TransactionCount,
                        budget.IsSystemGenerated))
                    .Where(item => item.Amount > 0m)
                    .OrderByDescending(item => item.Amount)
                    .ThenBy(item => item.Name)
                    .ToList();
            }
        }

        private IReadOnlyList<BudgetBreakdownItem> SalaryPieBreakdownItems =>
            budgetBreakdownChartView == BudgetBreakdownChartView.ActualSpend
                ? ActualBudgetBreakdownItems
                : BudgetBreakdownItems;

        private IReadOnlyList<BudgetBreakdownItem> SalaryBreakdownItems => SalaryPieBreakdownItems;

        private bool IsSpendBreakdownSelected =>
            budgetBreakdownChartView is BudgetBreakdownChartView.BudgetedSpend or BudgetBreakdownChartView.ActualSpend;

        private string SalaryBreakdownHeading => budgetBreakdownChartView switch
        {
            BudgetBreakdownChartView.ActualSpend => "Actual spend",
            BudgetBreakdownChartView.Expectations => "Budget expectations",
            _ => "Budgeted spend"
        };

        private decimal BudgetBreakdownTotal => budgetBreakdownChartView == BudgetBreakdownChartView.ActualSpend
            ? ActualBudgetBreakdownItems.Sum(item => item.Amount)
            : BudgetBreakdownItems.Sum(item => item.Amount);

        private decimal SalaryPieBreakdownTotal => budgetBreakdownChartView == BudgetBreakdownChartView.ActualSpend
            ? ActualBudgetBreakdownItems.Sum(item => item.Amount)
            : BudgetBreakdownTotal;

        private decimal MaxBudgetBreakdownAmount => BudgetBreakdownItems.Count == 0
            ? 0m
            : BudgetBreakdownItems.Max(item => item.Amount);

        private ApexCharts.ApexChartOptions<BudgetBreakdownItem> GetSalaryBreakdownPieOptions()
        {
            return SalaryPieBreakdownItems.Count > 6
                ? salaryBreakdownPieLegendOptions
                : salaryBreakdownPieOptions;
        }

        private ApexCharts.ApexChartOptions<BudgetBreakdownItem> GetSelectedBudgetBreakdownPieOptions()
        {
            return SelectedBudgetBreakdownItems.Count > 6
                ? budgetBreakdownPieLegendOptions
                : budgetBreakdownPieOptions;
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadBudgetsAsync(reloadPicker: true);
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (wasBudgetDialogOpen == IsAnyDialogOpen)
            {
                return;
            }

            wasBudgetDialogOpen = IsAnyDialogOpen;
            try
            {
                await JsRuntime.InvokeVoidAsync(
                    "document.body.classList.toggle",
                    "modal-scroll-lock",
                    IsAnyDialogOpen);
            }
            catch
            {
                // Scroll locking is progressive enhancement; failures should not crash the page.
            }
        }

        public async ValueTask DisposeAsync()
        {
            var pendingPeriod = periodLoad;
            periodLoad = null;
            pendingPeriod?.Cancel();
            CancelItemContentLoad();

            if (wasBudgetDialogOpen || isBudgetDialogOpen || isSalaryDialogOpen || isSalaryConfirmationOpen)
            {
                try
                {
                    await JsRuntime.InvokeVoidAsync(
                        "document.body.classList.remove",
                        "modal-scroll-lock");
                }
                catch
                {
                    // Ignore cleanup failures during circuit shutdown.
                }
            }
        }

        private async Task LoadBudgetsAsync(bool reloadPicker = false)
        {
            isLoading = true;
            errorMessage = null;
            actionErrorMessage = null;
            InvalidateItemContent();

            try
            {
                if (reloadPicker)
                {
                    await LoadPeriodOptionsAsync();
                }

                var choice = salaries.FirstOrDefault(period => GetSalaryKey(period) == selectedSalaryKey);
                if (applyNavigationTarget && LinkedBudgetMonth is not null &&
                    (choice?.Id != InitialBudgetPeriodId ||
                        !string.Equals(choice?.Month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), LinkedBudgetMonth, StringComparison.Ordinal)))
                {
                    errorMessage = "This exact budget period is no longer available.";
                    return;
                }

                if (!await LoadSelectedPeriodAsync())
                {
                    return;
                }

                if (applyNavigationTarget && LinkedBudgetMonth is not null && InitialBudgetItemId is int linkedItem &&
                    !budgets.Any(item => item.Id == linkedItem && item.BudgetId == InitialBudgetPeriodId &&
                        string.Equals(item.BudgetMonth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), LinkedBudgetMonth, StringComparison.Ordinal)))
                {
                    errorMessage = "This exact budget item is no longer available.";
                    return;
                }

                EnsureSelectedBudgetBelongsToSelectedMonth();
                if (applyNavigationTarget && InitialBudgetItemId is int targetId &&
                    BudgetMonthBudgets.Any(item => item.Id == targetId))
                {
                    selectedBudgetItemId = targetId;
                    EnsureBudgetDetailViewAvailable();
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
                applyNavigationTarget = false;
            }

            var contentLoad = LoadVisibleItemContentAsync();
            await InvokeAsync(StateHasChanged);
            await contentLoad;
        }

        private async Task<bool> LoadSelectedPeriodAsync()
        {
            var choice = salaries.FirstOrDefault(period => GetSalaryKey(period) == selectedSalaryKey);
            var previousLoad = periodLoad;
            using var load = new CancellationTokenSource();
            periodLoad = load;
            previousLoad?.Cancel();
            selectedPeriod = null;
            budgets = [];

            if (choice == null)
            {
                periodLoad = null;
                return true;
            }

            try
            {
                var query = $"budgetMonth={choice.Month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
                var summary = await ZakaInsightsClient.GetAsync<Budget>(
                    $"api/budgets/periods/{choice.Id}?{query}", load.Token);
                if (periodLoad != load)
                {
                    return false;
                }

                var items = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetItem>>(
                    $"api/budgets/items?budgetId={choice.Id}&{query}", load.Token);
                if (periodLoad != load)
                {
                    return false;
                }

                selectedPeriod = summary;
                budgets = items;
                return true;
            }
            catch (Exception) when (periodLoad != load || load.IsCancellationRequested)
            {
                return false;
            }
            finally
            {
                if (periodLoad == load)
                {
                    periodLoad = null;
                }
            }
        }

        private async Task LoadPeriodOptionsAsync()
        {
            salaries = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetPeriodOption>>("api/budgets/periods");
            var requestedSalary = applyNavigationTarget && InitialBudgetPeriodId.HasValue
                ? salaries.FirstOrDefault(salary => salary.Id == InitialBudgetPeriodId.Value &&
                    (LinkedBudgetMonth is null || string.Equals(salary.Month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), LinkedBudgetMonth, StringComparison.Ordinal)))
                : null;
            selectedSalaryKey = requestedSalary != null ? GetSalaryKey(requestedSalary) : GetInitialSalaryKey();
        }

        private async Task LoadRuleOptionsAsync()
        {
            try
            {
                ruleOptions = await ZakaInsightsClient.PostAsync<object, IReadOnlyList<BudgetRuleOptions>>(
                    "api/budgets/rule-options",
                    new { });
                ruleOptionsLoaded = true;
            }
            catch (Exception ex)
            {
                ruleOptions = [];
                actionErrorMessage = $"Budget item matching options could not be loaded. {ex.Message}";
            }
        }

        private async Task LoadTransactionCategoriesAsync()
        {
            try
            {
                transactionCategories = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategory>>("api/transaction-categories");
                transactionCategoriesLoaded = true;
            }
            catch (Exception ex)
            {
                transactionCategories = [];
                actionErrorMessage = $"Transaction categories could not be loaded. {ex.Message}";
            }
        }

        private async Task EnsureRuleOptionsLoadedAsync()
        {
            if (ruleOptionsLoaded || isLoadingBudgetFormOptions)
            {
                return;
            }

            isLoadingBudgetFormOptions = true;
            try
            {
                await LoadRuleOptionsAsync();
            }
            finally
            {
                isLoadingBudgetFormOptions = false;
            }
        }

        private async Task LoadVisibleItemContentAsync()
        {
            var item = SelectedBudget;
            var period = SelectedSalary;
            if (budgetWorkspaceView != BudgetWorkspaceView.BudgetItems || item == null || period == null)
            {
                CancelItemContentLoad();
                return;
            }

            var history = budgetDetailView == BudgetDetailView.SpendingHistory;
            var historyKey = GetRecurringBudgetHistoryKey(item);
            if (itemContentLoad != null && requestedContentItemId == item.Id && requestedHistory == history)
            {
                return;
            }

            CancelItemContentLoad();
            if ((history && recurringBudgetHistoryKey == historyKey) || (!history && transactionItemId == item.Id))
            {
                return;
            }

            using var load = new CancellationTokenSource();
            itemContentLoad = load;
            requestedContentItemId = item.Id;
            requestedHistory = history;
            isLoadingTransactions = !history;
            isLoadingRecurringBudgetHistory = history;

            try
            {
                if (history)
                {
                    var month = period.Month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    var rows = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetItem>>(
                        $"api/budgets/items/{item.Id}/history?budgetId={period.Id}&budgetMonth={month}", load.Token);
                    if (itemContentLoad == load)
                    {
                        recurringBudgetHistoryItems = rows;
                        recurringBudgetHistoryKey = historyKey;
                    }
                }
                else
                {
                    var rows = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetTransaction>>(
                        $"api/budgets/items/{item.Id}/transactions", load.Token);
                    if (itemContentLoad == load)
                    {
                        budgetTransactions = rows;
                        transactionItemId = item.Id;
                    }
                }
            }
            catch (OperationCanceledException) when (load.IsCancellationRequested)
            {
                // A newer selection superseded this read.
            }
            catch (Exception ex)
            {
                if (itemContentLoad == load)
                {
                    actionErrorMessage = history ? $"Spending history could not be loaded. {ex.Message}" : ex.Message;
                }
            }
            finally
            {
                if (itemContentLoad == load)
                {
                    itemContentLoad = null;
                    isLoadingTransactions = false;
                    isLoadingRecurringBudgetHistory = false;
                }
            }
        }

        private static string GetRecurringBudgetHistoryKey(BudgetItem budget)
        {
            return $"{budget.Name}|{budget.IsComponent}|{budget.ParentBudgetItemName ?? string.Empty}";
        }

        private void InvalidateRecurringBudgetHistory()
        {
            recurringBudgetHistoryItems = [];
            recurringBudgetHistoryKey = null;
        }

        private void CancelItemContentLoad()
        {
            var previousLoad = itemContentLoad;
            itemContentLoad = null;
            isLoadingTransactions = false;
            isLoadingRecurringBudgetHistory = false;
            previousLoad?.Cancel();
        }

        private void InvalidateItemContent()
        {
            CancelItemContentLoad();
            InvalidateRecurringBudgetHistory();
            transactionItemId = null;
            budgetTransactions = [];
            dailySpendBreakdown = EmptyValue;
        }

        private async Task SelectBudget(int budgetId)
        {
            if (selectedBudgetItemId != budgetId)
            {
                InvalidateItemContent();
            }

            selectedBudgetItemId = budgetId;
            EnsureBudgetDetailViewAvailable();
            actionErrorMessage = null;
            await LoadVisibleItemContentAsync();
        }

        private async Task OnBudgetListSearchChanged(ChangeEventArgs args)
        {
            budgetListSearch = args.Value?.ToString();
            var previousBudgetId = selectedBudgetItemId;
            EnsureSelectedBudgetBelongsToSelectedMonth();

            if (previousBudgetId != selectedBudgetItemId)
            {
                actionErrorMessage = null;
                InvalidateItemContent();
                await LoadVisibleItemContentAsync();
            }
        }

        private void ViewCategory(int categoryId)
        {
            NavigationManager.NavigateTo($"/transactions?view=categories&categoryId={categoryId}");
        }

        private async Task SelectParentBudget()
        {
            if (SelectedBudget?.ParentBudgetItemId == null)
            {
                return;
            }

            await SelectBudget(SelectedBudget.ParentBudgetItemId.Value);
        }

        private async Task OnBudgetMonthChanged(string? value)
        {
            if (value == selectedSalaryKey && SelectedSalary != null)
            {
                return;
            }

            selectedSalaryKey = value;
            isLoadingBudgetPeriod = true;
            actionErrorMessage = null;
            InvalidateItemContent();
            try
            {
                if (!await LoadSelectedPeriodAsync())
                {
                    return;
                }

                EnsureSelectedBudgetBelongsToSelectedMonth();
                ApplySelectedBudgetMonthToBudgetDates();
                budgetChartRenderVersion++;
            }
            catch (Exception ex)
            {
                if (value == selectedSalaryKey)
                {
                    actionErrorMessage = $"Budget period could not be loaded. {ex.Message}";
                }

                return;
            }
            finally
            {
                if (value == selectedSalaryKey)
                {
                    isLoadingBudgetPeriod = false;
                }
            }

            var contentLoad = LoadVisibleItemContentAsync();
            await InvokeAsync(StateHasChanged);
            await contentLoad;
        }

        private async Task SetBudgetDetailView(BudgetDetailView view)
        {
            if (view == BudgetDetailView.SpendingHistory && !CanViewRecurringBudgetHistory)
            {
                return;
            }

            budgetDetailView = view;
            actionErrorMessage = null;
            await LoadVisibleItemContentAsync();
        }

        private async Task SetBudgetWorkspaceView(BudgetWorkspaceView view)
        {
            budgetWorkspaceView = view;
            await LoadVisibleItemContentAsync();
        }

        private void SetBudgetBreakdownChartView(BudgetBreakdownChartView view)
        {
            budgetBreakdownChartView = view;
        }

        private void SetSelectedBudgetBreakdownChartView(BudgetItemBreakdownChartView view)
        {
            selectedBudgetBreakdownChartView = view;
        }

        private void SetSalaryBreakdownChartType(SalaryBreakdownChartType value)
        {
            salaryBreakdownChartType = value;
        }

        private string GetSalaryBreakdownChartTypeButtonClass(SalaryBreakdownChartType value)
        {
            return salaryBreakdownChartType == value
                ? "plain-panel-action active-view-button"
                : "plain-panel-action";
        }

        private string SalaryPieChartKey => $"{selectedSalaryKey}:salary-pie:{budgetBreakdownChartView}:{salaryBreakdownChartType}:{budgetChartRenderVersion}";

        private string SalaryBarChartKey => $"{selectedSalaryKey}:salary-bar:{budgetBreakdownChartView}:{salaryBreakdownChartType}:{budgetChartRenderVersion}";

        private string SalaryExpectationChartKey => $"{selectedSalaryKey}:salary-expectations:{budgetBreakdownChartView}:{budgetChartRenderVersion}";

        private string SelectedBudgetPieChartKey => $"{selectedSalaryKey}:{selectedBudgetItemId}:budget-pie:{selectedBudgetBreakdownChartView}:{budgetChartRenderVersion}";

        private string SelectedBudgetBarChartKey => $"{selectedSalaryKey}:{selectedBudgetItemId}:budget-bar:{selectedBudgetBreakdownChartView}:{budgetChartRenderVersion}";

        private string DailySpendChartKey => $"{selectedSalaryKey}:{selectedBudgetItemId}:daily:{dailySpendChartView}:{dailySpendBreakdown}:{budgetChartRenderVersion}";

        private string RecurringHistoryChartKey => $"{selectedSalaryKey}:{selectedBudgetItemId}:recurring-history:{recurringHistoryView}:{budgetChartRenderVersion}";

        private static void ApplyBudgetExpectationMarker(ApexCharts.DataPoint<BudgetBreakdownItem> point)
        {
            var item = point.Items?.FirstOrDefault();
            if (item == null || item.IsSystemGenerated)
            {
                return;
            }

            point.Goals =
            [
                new ApexCharts.DataPointGoal
                {
                    Name = "Budget item",
                    Value = item.Amount,
                    StrokeColor = "var(--budget-expectation-marker)",
                    StrokeHeight = 6
                }
            ];
        }

        private void SetDailySpendChartView(DailySpendChartView view)
        {
            dailySpendChartView = view;
        }

        private void SetDailySpendBreakdown(string value)
        {
            dailySpendBreakdown = value;
        }

        private void SetRecurringHistoryView(RecurringHistoryView view)
        {
            recurringHistoryView = view;
        }

        private async Task OpenCreateDialog()
        {
            if (IsSelectedBudgetFinalized)
            {
                actionErrorMessage = "This budget has been finalized. Budget items can no longer be added.";
                return;
            }

            editingBudgetItemId = null;
            budgetName = null;
            budgetIcon = DefaultBudgetIconKey;
            budgetIconSearch = null;
            budgetAmount = null;
            budgetPercentage = null;
            budgetAmountEntryMode = BudgetAmountEntryMode.Amount;
            budgetIsRecurring = false;
            budgetIsMinimumAmount = false;
            selectedSalaryKey ??= GetInitialSalaryKey();
            ApplySelectedBudgetMonthToBudgetDates();
            selectedTransactionCategoryId = null;
            budgetRules = [];
            componentBudgetIds = [];
            excludedComponentBudgetItemIds = [];
            ClearRuleForm();
            actionErrorMessage = null;
            if (!transactionCategoriesLoaded)
            {
                await LoadTransactionCategoriesAsync();
            }
            isBudgetDialogOpen = true;
        }

        private async Task OpenCreateSalaryDialog()
        {
            if (isLoadingSalarySetup)
            {
                return;
            }

            isLoadingSalarySetup = true;
            actionErrorMessage = null;
            try
            {
                var budgetMonth = GetNextUncoveredBudgetMonth();
                var proposal = await ZakaInsightsClient.GetAsync<BudgetPeriodProposal>(
                    $"api/budgets/proposal?budgetMonth={budgetMonth:yyyy-MM-dd}");

                editingBudgetPeriodId = null;
                ApplySalaryProposal(proposal);
                salaryPayDay = null;
                isSalaryDialogOpen = true;
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingSalarySetup = false;
            }
        }

        private async Task ChangeCreateSalaryMonthAsync(DateTime? selection)
        {
            if (!selection.HasValue || isLoadingSalarySetup || isSavingSalary)
            {
                return;
            }

            var month = new DateTime(selection.Value.Year, selection.Value.Month, 1);
            salaryFromMonth = month;
            salaryToMonth = null;
            salaryAmount = null;
            hasRecurringBudgetGap = false;
            recurringItemDrafts = [];
            isLoadingSalarySetup = true;
            actionErrorMessage = null;
            try
            {
                var proposal = await ZakaInsightsClient.GetAsync<BudgetPeriodProposal>(
                    $"api/budgets/proposal?budgetMonth={month:yyyy-MM-dd}");
                if (isSalaryDialogOpen && !editingBudgetPeriodId.HasValue)
                {
                    ApplySalaryProposal(proposal);
                }
            }
            catch
            {
                actionErrorMessage = "Couldn’t load that budget month. Choose the month again to retry.";
            }
            finally
            {
                isLoadingSalarySetup = false;
            }
        }

        private void ApplySalaryProposal(BudgetPeriodProposal proposal)
        {
            salaryAmount = proposal.SalaryIncome > 0m ? proposal.SalaryIncome : null;
            salaryFromMonth = proposal.BudgetMonth;
            salaryToMonth = proposal.BudgetMonth;
            hasRecurringBudgetGap = proposal.HasRecurringBudgetGap;
            recurringItemDrafts = (proposal.RecurringItems ?? []).Select(item => new RecurringItemDraft(item)).ToList();
        }

        private async Task OpenSalaryDialog()
        {
            if (SelectedSalary == null || !CanEditSelectedSalary)
            {
                await OpenCreateSalaryDialog();
                return;
            }

            OpenEditSalaryDialog();
        }

        private void OpenEditSalaryDialog()
        {
            if (SelectedSalary == null)
            {
                return;
            }

            editingBudgetPeriodId = SelectedSalary.Id;
            salaryAmount = SelectedSalary.Amount;
            salaryPayDay = SelectedSalary.PayDay;
            salaryFromMonth = SelectedSalary.FromMonth;
            salaryToMonth = SelectedSalary.ToMonth;
            actionErrorMessage = null;
            isSalaryDialogOpen = true;
        }

        private void CloseSalaryDialog()
        {
            isSalaryDialogOpen = false;
            isSalaryConfirmationOpen = false;
            editingBudgetPeriodId = null;
            actionErrorMessage = null;
        }

        private void CloseSalaryConfirmation()
        {
            isSalaryConfirmationOpen = false;
            actionErrorMessage = null;
        }

        private async Task OpenEditDialog()
        {
            if (SelectedBudget == null)
            {
                return;
            }

            if (SelectedBudget.IsSystemGenerated)
            {
                actionErrorMessage = "This budget item is managed by ZakaInsights and cannot be changed.";
                return;
            }

            if (IsSelectedBudgetFinalized)
            {
                actionErrorMessage = "This budget has been finalized. Budget items can no longer be changed.";
                return;
            }

            editingBudgetItemId = SelectedBudget.Id;
            budgetName = SelectedBudget.Name;
            budgetIcon = string.IsNullOrWhiteSpace(SelectedBudget.Icon) ? DefaultBudgetIconKey : SelectedBudget.Icon;
            budgetIconSearch = null;
            budgetAmount = SelectedBudget.Amount;
            budgetPercentage = null;
            budgetAmountEntryMode = BudgetAmountEntryMode.Amount;
            budgetIsRecurring = SelectedBudget.IsRecurring;
            budgetIsMinimumAmount = SelectedBudget.IsMinimumAmount;
            selectedSalaryKey = SelectedBudget.BudgetId.HasValue && SelectedBudget.BudgetMonth.HasValue
                ? GetSalaryKey(SelectedBudget.BudgetId.Value, SelectedBudget.BudgetMonth.Value)
                : GetActiveSalaryKey();
            budgetFromDate = SelectedBudget.FromDate;
            budgetToDate = SelectedBudget.ToDate;
            selectedTransactionCategoryId = SelectedBudget.TransactionCategoryId;
            componentBudgetIds = SelectedBudget.Components
                .Where(component => !component.IsExcluded)
                .Select(component => component.BudgetItemId)
                .ToList();
            excludedComponentBudgetItemIds = SelectedBudget.Components
                .Where(component => component.IsExcluded)
                .Select(component => component.BudgetItemId)
                .ToList();
            budgetRules = SelectedBudget.Rules
                .Select(rule => new CreateBudgetRuleRequest(
                    rule.Provider,
                    rule.Category,
                    rule.DescriptionValue,
                    rule.DescriptionMatchType,
                    rule.Name))
                .ToList();
            ClearRuleForm();
            actionErrorMessage = null;
            if (!transactionCategoriesLoaded)
            {
                await LoadTransactionCategoriesAsync();
            }
            isBudgetDialogOpen = true;
        }

        private void CloseBudgetDialog()
        {
            isBudgetDialogOpen = false;
            isBudgetRuleDialogOpen = false;
            editingBudgetItemId = null;
            selectedTransactionCategoryId = null;
            budgetIcon = DefaultBudgetIconKey;
            budgetIconSearch = null;
            budgetIsRecurring = false;
            budgetIsMinimumAmount = false;
            componentBudgetIds = [];
            excludedComponentBudgetItemIds = [];
            actionErrorMessage = null;
            ClearRuleForm();
        }

        private void AddRule()
        {
            if (IsAddRuleDisabled)
            {
                return;
            }

            var rules = ruleProviders
                .OrderBy(provider => provider)
                .Select(provider => new CreateBudgetRuleRequest(
                    provider,
                    Clean(ruleCategory),
                    Clean(ruleDescription),
                    string.IsNullOrWhiteSpace(ruleDescription)
                        ? null
                        : ruleDescriptionMatchType,
                    Clean(ruleName)))
                .ToList();

            if (editingBudgetRuleIndexes.Count > 0)
            {
                var insertIndex = editingBudgetRuleIndexes.Min();
                foreach (var index in editingBudgetRuleIndexes
                    .Where(index => index >= 0 && index < budgetRules.Count)
                    .Distinct()
                    .OrderByDescending(index => index))
                {
                    budgetRules.RemoveAt(index);
                }

                budgetRules.InsertRange(Math.Min(insertIndex, budgetRules.Count), rules);
            }
            else if (editingBudgetRuleIndex is { } ruleIndex && ruleIndex >= 0 && ruleIndex < budgetRules.Count)
            {
                budgetRules[ruleIndex] = rules[0];
                budgetRules.InsertRange(ruleIndex + 1, rules.Skip(1));
            }
            else
            {
                budgetRules.AddRange(rules);
            }

            ClearRuleForm();
            isBudgetRuleDialogOpen = false;
        }

        private async Task OpenCreateBudgetRuleDialog()
        {
            await EnsureRuleOptionsLoadedAsync();
            if (!isBudgetDialogOpen)
            {
                return;
            }

            ClearRuleForm();
            isBudgetRuleDialogOpen = true;
        }

        private async Task EditRule(int ruleIndex)
        {
            await EditRule([ruleIndex]);
        }

        private async Task EditRule(IReadOnlyList<int> ruleIndexes)
        {
            var indexes = ruleIndexes
                .Where(index => index >= 0 && index < budgetRules.Count)
                .Distinct()
                .OrderBy(index => index)
                .ToList();
            if (indexes.Count == 0)
            {
                return;
            }

            await EnsureRuleOptionsLoadedAsync();
            if (!isBudgetDialogOpen || indexes.Any(index => index >= budgetRules.Count))
            {
                return;
            }

            var ruleIndex = indexes[0];
            var rule = budgetRules[ruleIndex];
            editingBudgetRuleIndex = ruleIndex;
            editingBudgetRuleIndexes = indexes;
            ruleProviders = indexes
                .Select(index => budgetRules[index].Provider)
                .Where(provider => !string.IsNullOrWhiteSpace(provider))
                .Select(provider => provider!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            ruleCategory = rule.Category;
            ruleDescription = rule.DescriptionValue;
            ruleDescriptionMatchType = rule.DescriptionMatchType;
            ruleName = rule.Name;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
            isDescriptionDropdownOpen = false;
            isBudgetRuleDialogOpen = true;
        }

        private void CloseBudgetRuleDialog()
        {
            ClearRuleForm();
            isBudgetRuleDialogOpen = false;
        }

        private void OnBudgetCategoryChanged(int? categoryId)
        {
            selectedTransactionCategoryId = categoryId;
        }

        private void IncludeComponentBudget(int budgetId)
        {
            if (componentBudgetIds.Contains(budgetId))
            {
                componentBudgetIds.Remove(budgetId);
                return;
            }

            excludedComponentBudgetItemIds.Remove(budgetId);
            componentBudgetIds.Add(budgetId);
        }

        private void ExcludeComponentBudget(int budgetId)
        {
            if (excludedComponentBudgetItemIds.Contains(budgetId))
            {
                excludedComponentBudgetItemIds.Remove(budgetId);
                return;
            }

            componentBudgetIds.Remove(budgetId);
            excludedComponentBudgetItemIds.Add(budgetId);
        }

        private void RemoveRule(int ruleIndex)
        {
            RemoveRule([ruleIndex]);
        }

        private void RemoveRule(IReadOnlyList<int> ruleIndexes)
        {
            var indexes = ruleIndexes
                .Where(index => index >= 0 && index < budgetRules.Count)
                .Distinct()
                .OrderByDescending(index => index)
                .ToList();
            if (indexes.Count == 0)
            {
                return;
            }

            foreach (var index in indexes)
            {
                budgetRules.RemoveAt(index);
            }

            ClearRuleForm();
        }

        private async Task SaveBudget()
        {
            if (isSavingBudget)
            {
                return;
            }

            isSavingBudget = true;
            try
            {
                await ExecuteBudgetActionAsync(async () =>
                {
                    var transactionCategoryId = selectedTransactionCategoryId;
                    var rules = budgetRules;
                    var componentIds = componentBudgetIds;
                    var excludedComponentIds = excludedComponentBudgetItemIds;
                    var salary = SelectedSalary ?? throw new InvalidOperationException("Choose a salary month.");

                    if (editingBudgetItemId.HasValue)
                    {
                        var request = new UpdateBudgetItemRequest(
                            budgetName?.Trim() ?? string.Empty,
                            ResolvedBudgetAmount,
                            salary.Id,
                            salary.Month,
                            budgetFromDate,
                            budgetToDate,
                            budgetIsRecurring,
                            budgetIsMinimumAmount,
                            transactionCategoryId,
                            rules,
                            componentIds,
                            excludedComponentIds,
                            budgetIcon);

                        var budget = await ZakaInsightsClient.PutAsync<UpdateBudgetItemRequest, BudgetItem>(
                            $"api/budgets/items/{editingBudgetItemId.Value}",
                            request);
                        selectedBudgetItemId = budget.Id;
                    }
                    else
                    {
                        var request = new CreateBudgetItemRequest(
                            budgetName?.Trim() ?? string.Empty,
                            ResolvedBudgetAmount,
                            salary.Id,
                            salary.Month,
                            budgetFromDate,
                            budgetToDate,
                            budgetIsRecurring,
                            budgetIsMinimumAmount,
                            transactionCategoryId,
                            rules,
                            componentIds,
                            excludedComponentIds,
                            budgetIcon);

                        var budget = await ZakaInsightsClient.PostAsync<CreateBudgetItemRequest, BudgetItem>(
                            "api/budgets/items",
                            request);
                        selectedBudgetItemId = budget.Id;
                    }

                    isBudgetDialogOpen = false;
                    await LoadBudgetsAsync();
                });
            }
            finally
            {
                isSavingBudget = false;
            }
        }

        private async Task SaveSalary()
        {
            if (IsSaveSalaryDisabled) return;

            if (!editingBudgetPeriodId.HasValue)
            {
                actionErrorMessage = null;
                isSalaryConfirmationOpen = true;
                return;
            }

            await SaveSalaryCore(true);
        }

        private async Task ConfirmSalary()
        {
            await SaveSalaryCore(true);
        }

        private async Task SaveSalaryCore(bool confirmed)
        {
            if (IsSaveSalaryDisabled)
            {
                return;
            }

            isSavingSalary = true;
            try
            {
                await ExecuteBudgetActionAsync(async () =>
                {
                    var request = new CreateBudgetRequest(
                        salaryAmount ?? 0m,
                        salaryPayDay ?? 1,
                        salaryFromMonth ?? DateTime.Today,
                        salaryToMonth ?? DateTime.Today,
                        confirmed,
                        editingBudgetPeriodId.HasValue ? null : recurringItemDrafts
                            .Where(draft => draft.Selected)
                            .Select(draft => new RecurringBudgetItemSelection(draft.Item.Id, draft.Amount ?? 0m)).ToList());

                    IReadOnlyList<Budget> created;
                    if (editingBudgetPeriodId.HasValue)
                    {
                        var updateRequest = new UpdateBudgetRequest(
                            request.Amount,
                            request.PayDay,
                            request.FromMonth,
                            request.ToMonth);
                        created = await ZakaInsightsClient.PutAsync<UpdateBudgetRequest, IReadOnlyList<Budget>>(
                            $"api/budgets/{editingBudgetPeriodId.Value}",
                            updateRequest);
                    }
                    else
                    {
                        created = await ZakaInsightsClient.PostAsync<CreateBudgetRequest, IReadOnlyList<Budget>>(
                            "api/budgets",
                            request);
                    }

                    var createdBudget = created.FirstOrDefault();
                    if (createdBudget != null)
                    {
                        selectedSalaryKey = GetSalaryKey(createdBudget.Id, createdBudget.Month);
                    }
                    isSalaryDialogOpen = false;
                    isSalaryConfirmationOpen = false;
                    editingBudgetPeriodId = null;
                    await LoadBudgetsAsync(reloadPicker: true);
                    ApplySelectedBudgetMonthToBudgetDates();
                });
            }
            finally
            {
                isSavingSalary = false;
            }
        }

        private void OpenDeleteBudgetDialog()
        {
            if (SelectedBudget == null)
            {
                return;
            }

            if (IsSelectedBudgetFinalized)
            {
                actionErrorMessage = "This budget has been finalized. Budget items can no longer be removed.";
                return;
            }

            actionErrorMessage = null;
            isDeleteBudgetDialogOpen = true;
        }

        private void CloseDeleteBudgetDialog()
        {
            isDeleteBudgetDialogOpen = false;
            actionErrorMessage = null;
        }

        private async Task ConfirmDeleteSelectedBudget()
        {
            if (SelectedBudget == null || isDeletingBudget)
            {
                return;
            }

            isDeletingBudget = true;
            actionErrorMessage = null;
            try
            {
                await ZakaInsightsClient.DeleteAsync($"api/budgets/items/{SelectedBudget.Id}");
                isDeleteBudgetDialogOpen = false;
                selectedBudgetItemId = null;
                await LoadBudgetsAsync();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingBudget = false;
            }
        }

        private static string FormatDeleteBudgetPeriod(Budget period) =>
            period.FromMonth == period.ToMonth
                ? FormatMonth(period.Month)
                : $"{FormatMonth(period.FromMonth)} – {FormatMonth(period.ToMonth)}";

        private void OpenDeleteBudgetPeriodDialog()
        {
            if (SelectedSalary is not { IsFinalized: false } period || isDeletingBudgetPeriod || isFinalizingBudget)
            {
                return;
            }

            actionErrorMessage = null;
            budgetPeriodToDelete = period;
        }

        private void CloseDeleteBudgetPeriodDialog()
        {
            if (!isDeletingBudgetPeriod)
            {
                budgetPeriodToDelete = null;
                actionErrorMessage = null;
            }
        }

        private async Task ConfirmDeleteBudgetPeriod()
        {
            if (budgetPeriodToDelete is not { } period || isDeletingBudgetPeriod)
            {
                return;
            }

            isDeletingBudgetPeriod = true;
            actionErrorMessage = null;
            try
            {
                await ZakaInsightsClient.DeleteAsync($"api/budgets/{period.Id}");
                budgetPeriodToDelete = null;
                salaries = salaries.Where(option => option.Id != period.Id).ToList();
                selectedSalaryKey = null;
                selectedBudgetItemId = null;
                selectedPeriod = null;
                budgets = [];
                await LoadBudgetsAsync(reloadPicker: true);
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("finalized", StringComparison.OrdinalIgnoreCase))
                {
                    budgetPeriodToDelete = null;
                    await LoadBudgetsAsync(reloadPicker: true);
                }

                actionErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingBudgetPeriod = false;
            }
        }

        private void OpenFinalizeBudgetDialog()
        {
            if (!CanFinalizeSelectedBudget)
            {
                return;
            }

            actionErrorMessage = null;
            isFinalizeBudgetDialogOpen = true;
        }

        private void CloseFinalizeBudgetDialog()
        {
            if (isFinalizingBudget)
            {
                return;
            }

            isFinalizeBudgetDialogOpen = false;
            actionErrorMessage = null;
        }

        private async Task ConfirmFinalizeBudget()
        {
            if (SelectedSalary == null || isFinalizingBudget)
            {
                return;
            }

            isFinalizingBudget = true;
            actionErrorMessage = null;
            try
            {
                await ZakaInsightsClient.PostAsync<object, Budget>(
                    $"api/budgets/{SelectedSalary.Id}/finalize",
                    new object());
                isFinalizeBudgetDialogOpen = false;
                await LoadBudgetsAsync(reloadPicker: true);
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isFinalizingBudget = false;
            }
        }

        private void EnsureSelectedBudgetBelongsToSelectedMonth()
        {
            var previousBudgetId = selectedBudgetItemId;
            if (SelectedSalary == null)
            {
                selectedBudgetItemId = null;
                EnsureBudgetDetailViewAvailable();
                if (previousBudgetId != selectedBudgetItemId)
                {
                    InvalidateRecurringBudgetHistory();
                }

                return;
            }

            var monthBudgets = VisibleBudgets;
            if (selectedBudgetItemId.HasValue && monthBudgets.Any(budget => budget.Id == selectedBudgetItemId.Value))
            {
                EnsureBudgetDetailViewAvailable();
                return;
            }

            selectedBudgetItemId = monthBudgets.FirstOrDefault()?.Id;
            EnsureBudgetDetailViewAvailable();
            if (previousBudgetId != selectedBudgetItemId)
            {
                InvalidateRecurringBudgetHistory();
            }
        }

        private void EnsureBudgetDetailViewAvailable()
        {
            if (budgetDetailView == BudgetDetailView.SpendingHistory && !CanViewRecurringBudgetHistory)
            {
                budgetDetailView = BudgetDetailView.Transactions;
            }
        }

        private async Task ExecuteBudgetActionAsync(Func<Task> action)
        {
            actionErrorMessage = null;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
        }

        private string GetBudgetCardClass(BudgetItem budget)
        {
            var classes = new List<string>();
            if (budget.Id == SelectedBudget?.Id)
            {
                classes.Add("selected");
            }

            if (budget.IsSystemGenerated)
            {
                classes.Add("system-budget-card");
            }

            return string.Join(' ', classes);
        }

        private static string GetBudgetIcon(string? icon)
        {
            var selectedIcon = BudgetIconOptions.FirstOrDefault(option =>
                string.Equals(option.Key, icon, StringComparison.OrdinalIgnoreCase));

            return selectedIcon?.Icon ?? BudgetIconOptions[0].Icon;
        }

        private static string GetBudgetIconLabel(string? icon)
        {
            var selectedIcon = BudgetIconOptions.FirstOrDefault(option =>
                string.Equals(option.Key, icon, StringComparison.OrdinalIgnoreCase));

            return selectedIcon?.Label ?? BudgetIconOptions[0].Label;
        }

        private static IReadOnlyList<BudgetIconOption> FilterIconOptions(
            IReadOnlyList<BudgetIconOption> options,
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

        private string GetBudgetIconOptionClass(BudgetIconOption option)
        {
            return string.Equals(budgetIcon, option.Key, StringComparison.OrdinalIgnoreCase)
                ? "selected"
                : string.Empty;
        }

        private string GetBudgetViewButtonClass(BudgetDetailView view)
        {
            return budgetDetailView == view ? "active-view-button" : string.Empty;
        }

        private string GetBudgetWorkspaceButtonClass(BudgetWorkspaceView view)
        {
            return budgetWorkspaceView == view ? "active-view-button" : string.Empty;
        }

        private string GetDailySpendChartButtonClass(DailySpendChartView view)
        {
            return dailySpendChartView == view ? "active-view-button" : string.Empty;
        }

        private string GetRecurringHistoryViewButtonClass(RecurringHistoryView view)
        {
            return recurringHistoryView == view ? "active-view-button" : string.Empty;
        }

        private void ToggleBudgetRules()
        {
            showBudgetRules = !showBudgetRules;
        }

        private static decimal GetBudgetProgressWidth(BudgetItem budget)
        {
            if (budget.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, Math.Max(0m, budget.SpentAmount / budget.Amount * 100m));
        }

        private decimal GetBudgetUsage(BudgetItem budget)
        {
            if (IsIncomeSystemBudget(budget))
            {
                return 0m;
            }

            if (budget.IsSystemGenerated)
            {
                return GetUnbudgetedContribution();
            }

            if (budget.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Max(0m, budget.SpentAmount / budget.Amount * 100m);
        }

        private static decimal GetBudgetRemainingAmount(BudgetItem budget)
        {
            return Math.Max(0m, budget.Amount - budget.SpentAmount);
        }

        private static decimal GetBudgetRemainingUsage(BudgetItem budget)
        {
            if (budget.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Max(0m, GetBudgetRemainingAmount(budget) / budget.Amount * 100m);
        }

        private static decimal GetBudgetOverspendAmount(BudgetItem budget)
        {
            return budget.IsSystemGenerated || budget.IsMinimumAmount
                ? 0m
                : Math.Max(0m, budget.SpentAmount - budget.Amount);
        }

        private static bool IsOverBudget(BudgetItem budget)
        {
            return GetBudgetOverspendAmount(budget) > 0m;
        }

        private static bool IsUnallocatedSystemBudget(BudgetItem budget)
        {
            return budget.IsSystemGenerated &&
                (string.Equals(budget.Name, UnallocatedSystemBudgetName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(budget.Name, LegacyUnallocatedSystemBudgetName, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsIncomeSystemBudget(BudgetItem budget)
        {
            return budget.IsSystemGenerated &&
                string.Equals(budget.Name, IncomeSystemBudgetName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAmountOnlySystemBudget(BudgetItem budget)
        {
            return IsIncomeSystemBudget(budget) || IsUnallocatedSystemBudget(budget);
        }

        private static decimal GetBudgetOverspendUsage(BudgetItem budget)
        {
            if (budget.Amount <= 0m)
            {
                return 0m;
            }

            return GetBudgetOverspendAmount(budget) / budget.Amount * 100m;
        }

        private static decimal GetBudgetTargetShortfallAmount(BudgetItem budget)
        {
            return budget.IsMinimumAmount
                ? Math.Max(0m, budget.Amount - budget.SpentAmount)
                : 0m;
        }

        private static decimal GetBudgetAmountAboveTarget(BudgetItem budget)
        {
            return budget.IsMinimumAmount
                ? Math.Max(0m, budget.SpentAmount - budget.Amount)
                : 0m;
        }

        private static string GetBudgetAmountTargetLabel(BudgetItem budget)
        {
            return budget.IsMinimumAmount ? "Minimum target" : "Maximum target";
        }

        private static string GetBudgetOverviewClass(BudgetItem budget)
        {
            if (budget.IsMinimumAmount)
            {
                return GetBudgetTargetShortfallAmount(budget) > 0m
                    ? "budget-overview-card budget-overview-warning"
                    : "budget-overview-card budget-overview-positive";
            }

            if (IsOverBudget(budget))
            {
                return "budget-overview-card budget-overview-warning";
            }

            return IsLowSpend(budget)
                    ? "budget-overview-card budget-overview-low"
                    : "budget-overview-card";
        }

        private static bool IsLowSpend(BudgetItem budget)
        {
            return !budget.IsSystemGenerated &&
                !budget.IsMinimumAmount &&
                budget.Amount > 0m &&
                budget.SpentAmount / budget.Amount * 100m < 25m;
        }

        private static string GetBudgetOverviewProgressStyle(BudgetItem budget)
        {
            var width = GetBudgetProgressWidth(budget)
                .ToString("0.##", CultureInfo.InvariantCulture);
            return $"--width: {width}%;";
        }

        private static string GetBudgetOverviewStatusIcon(BudgetItem budget)
        {
            if (budget.IsMinimumAmount)
            {
                return GetBudgetTargetShortfallAmount(budget) > 0m
                    ? Icons.Material.Rounded.ArrowDownward
                    : Icons.Material.Rounded.ArrowUpward;
            }

            return IsOverBudget(budget)
                ? Icons.Material.Rounded.ArrowUpward
                : IsLowSpend(budget)
                    ? Icons.Material.Rounded.Remove
                    : Icons.Material.Rounded.Check;
        }

        private string GetBudgetOverviewStatusLabel(BudgetItem budget)
        {
            if (budget.IsMinimumAmount)
            {
                var shortfall = GetBudgetTargetShortfallAmount(budget);
                return shortfall > 0m
                    ? $"{FormatCurrency(shortfall)} below target"
                    : $"{FormatCurrency(GetBudgetAmountAboveTarget(budget))} above target";
            }

            return IsOverBudget(budget)
                ? $"{FormatCurrency(GetBudgetOverspendAmount(budget))} over budget"
                : $"{FormatCurrency(GetBudgetRemainingAmount(budget))} remaining";
        }

        private decimal GetSalaryUsage(Budget salary)
        {
            if (salary.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, Math.Max(0m, SelectedSalaryBudgetedAmount / salary.Amount * 100m));
        }

        private decimal GetUnbudgetedContribution()
        {
            if (SelectedTotalBudgetSpend <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, Math.Max(0m, SelectedUnbudgetedSpentAmount / SelectedTotalBudgetSpend * 100m));
        }

        private string GetUnallocatedTransactionLabel()
        {
            return SelectedUnbudgetedTransactionCount == 1
                ? "1 transaction"
                : $"{SelectedUnbudgetedTransactionCount:N0} transactions";
        }

        private decimal GetSalaryRemainingUsage(Budget salary)
        {
            if (salary.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, Math.Max(0m, SelectedSalaryRemainingAmount / salary.Amount * 100m));
        }

        private void ApplySelectedBudgetMonthToBudgetDates()
        {
            if (SelectedSalary == null)
            {
                budgetFromDate = DateTime.Today.AddDays(1 - DateTime.Today.Day);
                budgetToDate = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1).AddDays(-1);
                return;
            }

            budgetFromDate = SelectedSalary.PeriodStartDate;
            budgetToDate = SelectedSalary.PeriodEndDate;
        }

        private static string GetBudgetPeriodLabel(BudgetItem budget)
        {
            return (budget.FromDate, budget.ToDate) switch
            {
                ({ } from, { } to) => $"{FormatDate(from)} - {FormatDate(to)}",
                ({ } from, null) => $"From {FormatDate(from)}",
                (null, { } to) => $"Until {FormatDate(to)}",
                _ => "All imported transactions"
            };
        }

        private string FormatBudgetListAmount(BudgetItem budget)
        {
            if (IsIncomeSystemBudget(budget))
            {
                return FormatCurrency(budget.SpentAmount);
            }

            var usage = GetBudgetUsage(budget).ToString("0.#", CultureInfo.InvariantCulture);
            return budget.IsSystemGenerated
                ? $"{FormatCurrency(budget.SpentAmount)} ({usage}%)"
                : $"{FormatCurrency(budget.SpentAmount)} / {FormatCurrency(budget.Amount)} ({usage}%)";
        }

        private static string? GetBudgetListMetaLabel(BudgetItem budget)
        {
            if (budget.IsSystemGenerated)
            {
                return "System budget item";
            }

            return GetBudgetParentLabel(budget);
        }

        private static string GetBudgetBasisLabel(BudgetItem budget)
        {
            if (IsIncomeSystemBudget(budget))
            {
                return "System income";
            }

            if (budget.IsSystemGenerated)
            {
                return "System budget item";
            }

            var parts = new List<string>();
            if (budget.TransactionCategoryId.HasValue)
            {
                parts.Add("category");
            }

            if (budget.Rules.Count > 0)
            {
                parts.Add("rules");
            }

            if (budget.Components.Any(component => !component.IsExcluded))
            {
                parts.Add("budgets");
            }

            if (budget.Components.Any(component => component.IsExcluded))
            {
                parts.Add("exclusions");
            }

            var basis = parts.Count == 0
                ? "based on rules"
                : $"based on {string.Join(", ", parts)}";

            return budget.IsComponent
                ? $"Absorbed - {basis}"
                : char.ToUpperInvariant(basis[0]) + basis[1..];
        }

        private static string? GetBudgetParentLabel(BudgetItem budget)
        {
            return budget.IsComponent && !string.IsNullOrWhiteSpace(budget.ParentBudgetItemName)
                ? $"Parent: {budget.ParentBudgetItemName}"
                : null;
        }

        private static string GetBudgetRuleSectionLabel(BudgetItem budget)
        {
            if (budget.ParentBudgetItemId.HasValue)
            {
                return "Parent budget item";
            }

            var sourceCount = GetBudgetRuleSectionCount(budget);
            if (sourceCount > 1)
            {
                return "Budget item sources";
            }

            if (budget.Components.Count > 0)
            {
                return "Budget items";
            }

            return budget.TransactionCategoryId.HasValue
                ? "Category"
                : "Custom rules";
        }

        private static IReadOnlyList<BudgetRuleDisplayRow> GetBudgetRuleRows(IReadOnlyList<BudgetRule> rules)
        {
            return GetBudgetRuleRows(rules.Select((rule, index) => new BudgetRuleGroupSource(
                index,
                rule.Name,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                rule.DescriptionMatchType)));
        }

        private static IReadOnlyList<BudgetRuleDisplayRow> GetBudgetRuleRows(IReadOnlyList<CreateBudgetRuleRequest> rules)
        {
            return GetBudgetRuleRows(rules.Select((rule, index) => new BudgetRuleGroupSource(
                index,
                rule.Name,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                rule.DescriptionMatchType)));
        }

        private static IReadOnlyList<BudgetRuleDisplayRow> GetBudgetRuleRows(IEnumerable<BudgetRuleGroupSource> rules)
        {
            return rules
                .GroupBy(rule => new BudgetRuleGroupKey(
                    NormalizeRuleGroupValue(rule.Name),
                    NormalizeRuleGroupValue(rule.Category),
                    NormalizeRuleGroupValue(rule.DescriptionValue),
                    rule.DescriptionMatchType))
                .Select(group =>
                {
                    var first = group.First();
                    var providers = group
                        .Select(rule => string.IsNullOrWhiteSpace(rule.Provider) ? "All providers" : rule.Provider)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(provider => provider)
                        .ToList();
                    var providerText = string.Join(", ", providers);
                    var description = FormatRuleDescription(first.DescriptionValue, first.DescriptionMatchType);
                    var label = GetRuleLabel(new CreateBudgetRuleRequest(
                        providerText,
                        first.Category,
                        first.DescriptionValue,
                        first.DescriptionMatchType,
                        first.Name));

                    return new BudgetRuleDisplayRow(
                        first.Name,
                        providerText,
                        first.Category,
                        description,
                        label,
                        group.Select(rule => rule.Index).OrderBy(index => index).ToList());
                })
                .OrderBy(row => row.Name ?? row.Category ?? row.Description)
                .ThenBy(row => row.Providers)
                .ToList();
        }

        private static int GetBudgetRuleSectionCount(BudgetItem budget)
        {
            var ruleCount = GetBudgetRuleRows(budget.Rules).Count;

            if (budget.ParentBudgetItemId.HasValue)
            {
                return 1 + ruleCount;
            }

            return (budget.TransactionCategoryId.HasValue ? 1 : 0) +
                budget.Components.Count +
                ruleCount;
        }

        private static string GetRuleLabel(BudgetRule rule)
        {
            return GetRuleLabel(new CreateBudgetRuleRequest(
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                rule.DescriptionMatchType,
                rule.Name));
        }

        private static string FormatRuleProvider(BudgetRule rule)
        {
            return string.IsNullOrWhiteSpace(rule.Provider) ? "All providers" : rule.Provider;
        }

        private static string FormatRuleMatch(BudgetRule rule)
        {
            return (string.IsNullOrWhiteSpace(rule.Category), string.IsNullOrWhiteSpace(rule.DescriptionValue)) switch
            {
                (false, false) => "Category + description",
                (false, true) => "Category",
                (true, false) => "Description",
                _ => "Rule"
            };
        }

        private static string FormatRuleValue(BudgetRule rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionValue) ? null : $"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            return string.Join(" + ", parts);
        }

        private static string FormatRuleDescription(string? descriptionValue, DescriptionMatchType? matchType)
        {
            return string.IsNullOrWhiteSpace(descriptionValue)
                ? "-"
                : $"{FormatDescriptionMatchType(matchType)} \"{descriptionValue}\"";
        }

        private static string GetRuleLabel(CreateBudgetRuleRequest rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Provider) ? null : rule.Provider,
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionValue) ? null : $"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            var match = string.Join(" + ", parts);
            return string.IsNullOrWhiteSpace(rule.Name) ? match : $"{rule.Name}: {match}";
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

        private static string NormalizeRuleGroupValue(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

        private static string FormatCurrency(decimal amount)
        {
            return amount.ToString("C", CurrencyCulture);
        }

        private string FormatBudgetPercentagePreview()
        {
            return SelectedSalary == null || budgetPercentage is null or <= 0m
                ? string.Empty
                : $"{budgetPercentage.Value:0.##}% of {FormatCurrency(SelectedSalary.AvailableAmount)} remaining spend = {FormatCurrency(ResolvedBudgetAmount)}";
        }

        private void SetBudgetPercentage(decimal? value)
        {
            budgetPercentage = value.HasValue
                ? Math.Clamp(value.Value, 0m, 100m)
                : null;
        }

        private static string FormatCompactCurrency(decimal amount)
        {
            if (amount >= 1000m)
            {
                return $"R{amount / 1000m:0.#}k";
            }

            return amount.ToString("C0", CurrencyCulture);
        }

        private decimal GetDailySpendHeight(decimal amount)
        {
            if (MaxDailySpend <= 0m)
            {
                return 0m;
            }

            return Math.Clamp(amount / MaxDailySpend * 100m, 4m, 100m);
        }

        private decimal GetBudgetBreakdownHeight(decimal amount)
        {
            if (MaxBudgetBreakdownAmount <= 0m)
            {
                return 0m;
            }

            return Math.Clamp(amount / MaxBudgetBreakdownAmount * 100m, 4m, 100m);
        }

        private decimal GetSelectedBudgetBreakdownHeight(decimal amount)
        {
            if (MaxSelectedBudgetBreakdownAmount <= 0m)
            {
                return 0m;
            }

            return Math.Clamp(amount / MaxSelectedBudgetBreakdownAmount * 100m, 4m, 100m);
        }

        private decimal GetBudgetBreakdownPercent(decimal amount)
        {
            if (SalaryPieBreakdownTotal <= 0m)
            {
                return 0m;
            }

            return Math.Max(0m, amount / SalaryPieBreakdownTotal * 100m);
        }

        private decimal GetSelectedBudgetBreakdownPercent(decimal amount)
        {
            if (SelectedBudgetBreakdownTotal <= 0m)
            {
                return 0m;
            }

            return Math.Max(0m, amount / SelectedBudgetBreakdownTotal * 100m);
        }

        private string GetBudgetBreakdownPieStyle()
        {
            if (BudgetBreakdownTotal <= 0m)
            {
                return "--slice-1: 0%; --slice-2: 0%; --slice-3: 0%;";
            }

            var topItems = BudgetBreakdownItems.Take(3).ToList();
            var first = topItems.ElementAtOrDefault(0)?.Amount ?? 0m;
            var second = topItems.ElementAtOrDefault(1)?.Amount ?? 0m;
            var third = topItems.ElementAtOrDefault(2)?.Amount ?? 0m;
            var firstEnd = GetBudgetBreakdownPercent(first);
            var secondEnd = firstEnd + GetBudgetBreakdownPercent(second);
            var thirdEnd = secondEnd + GetBudgetBreakdownPercent(third);

            return $"--slice-1: {firstEnd.ToString("0.##", CultureInfo.InvariantCulture)}%; " +
                $"--slice-2: {secondEnd.ToString("0.##", CultureInfo.InvariantCulture)}%; " +
                $"--slice-3: {thirdEnd.ToString("0.##", CultureInfo.InvariantCulture)}%;";
        }

        private string GetSelectedBudgetBreakdownPieStyle()
        {
            if (SelectedBudgetBreakdownTotal <= 0m)
            {
                return "--slice-1: 0%; --slice-2: 0%; --slice-3: 0%;";
            }

            var topItems = SelectedBudgetBreakdownItems.Take(3).ToList();
            var first = topItems.ElementAtOrDefault(0)?.Amount ?? 0m;
            var second = topItems.ElementAtOrDefault(1)?.Amount ?? 0m;
            var third = topItems.ElementAtOrDefault(2)?.Amount ?? 0m;
            var firstEnd = GetSelectedBudgetBreakdownPercent(first);
            var secondEnd = firstEnd + GetSelectedBudgetBreakdownPercent(second);
            var thirdEnd = secondEnd + GetSelectedBudgetBreakdownPercent(third);

            return $"--slice-1: {firstEnd.ToString("0.##", CultureInfo.InvariantCulture)}%; " +
                $"--slice-2: {secondEnd.ToString("0.##", CultureInfo.InvariantCulture)}%; " +
                $"--slice-3: {thirdEnd.ToString("0.##", CultureInfo.InvariantCulture)}%;";
        }

        private static string FormatDate(DateTime date)
        {
            return date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string FormatMonth(DateTime date)
        {
            return date.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string FormatShortDate(DateTime date)
        {
            return date.ToString("dd MMM", CultureInfo.InvariantCulture);
        }

        private void ClearRuleForm()
        {
            editingBudgetRuleIndex = null;
            editingBudgetRuleIndexes = [];
            ruleProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ruleCategory = null;
            ruleDescription = null;
            ruleDescriptionMatchType = null;
            ruleName = null;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
            isDescriptionDropdownOpen = false;
        }

        private Task OnRuleProvidersChanged(IEnumerable<string> values)
        {
            ruleProviders = values
                .Select(Clean)
                .Where(value => value != null)
                .Select(value => value!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            ruleCategory = null;
            ruleDescription = null;
            ruleDescriptionMatchType = null;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
            isDescriptionDropdownOpen = false;
            return Task.CompletedTask;
        }

        private void ToggleCategoryDropdown()
        {
            if (ruleProviders.Count == 0)
            {
                return;
            }

            isCategoryDropdownOpen = !isCategoryDropdownOpen;
            isDescriptionDropdownOpen = false;
        }

        private void ToggleDescriptionDropdown()
        {
            if (ruleProviders.Count == 0 || !IsDescriptionExactMatch)
            {
                return;
            }

            isDescriptionDropdownOpen = !isDescriptionDropdownOpen;
            isCategoryDropdownOpen = false;
        }

        private void OnRuleDescriptionMatchTypeChanged(DescriptionMatchType? value)
        {
            ruleDescriptionMatchType = value;
            descriptionSearch = null;
            isDescriptionDropdownOpen = false;
        }

        private void SelectCategory(string category)
        {
            ruleCategory = category;
            ruleDescription = null;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
        }

        private void SelectDescription(string description)
        {
            ruleDescription = description;
            descriptionSearch = null;
            isDescriptionDropdownOpen = false;
        }

        private static IEnumerable<string> FilterOptions(IEnumerable<string> options, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return options;
            }

            return options
                .Where(option => option.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        private static string FormatSelectedRuleProviders(IReadOnlyList<string> providers)
        {
            return providers.Count switch
            {
                0 => "Select providers",
                1 => providers[0],
                _ => $"{providers.Count} providers"
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private bool MatchesBudgetListSearch(BudgetItem budget)
        {
            var search = Clean(budgetListSearch);
            if (search == null)
            {
                return true;
            }

            return budget.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                GetBudgetPeriodLabel(budget).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (GetBudgetListMetaLabel(budget)?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        private static string GetSalaryKey(BudgetPeriodOption salary)
        {
            return GetSalaryKey(salary.Id, salary.Month);
        }

        private static string GetSalaryKey(int salaryId, DateTime month)
        {
            return $"{salaryId}:{month.Year:D4}-{month.Month:D2}";
        }

        private DateTime GetNextUncoveredBudgetMonth()
        {
            var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            while (salaries.Any(salary => salary.FromMonth.Date <= month.Date && salary.ToMonth.Date >= month.Date))
            {
                month = month.AddMonths(1);
            }

            return month;
        }

        private string? GetActiveSalaryKey()
        {
            var today = DateTime.Today.Date;
            var currentSalary = salaries.FirstOrDefault(salary =>
                salary.PeriodStartDate.Date <= today &&
                today <= salary.PeriodEndDate.Date);

            if (currentSalary != null)
            {
                return GetSalaryKey(currentSalary);
            }

            return null;
        }

        private string? GetInitialSalaryKey()
        {
            if (!string.IsNullOrWhiteSpace(selectedSalaryKey) &&
                salaries.Any(salary => GetSalaryKey(salary) == selectedSalaryKey))
            {
                return selectedSalaryKey;
            }

            var fallbackSalary = salaries.FirstOrDefault();
            return GetActiveSalaryKey() ?? (fallbackSalary == null ? null : GetSalaryKey(fallbackSalary));
        }

        private enum BudgetDetailView
        {
            Transactions,
            DailySpend,
            Breakdown,
            SpendingHistory
        }

        private enum BudgetAmountEntryMode
        {
            Amount,
            Percentage
        }

        private enum BudgetWorkspaceView
        {
            BudgetItems,
            Breakdown
        }

        private enum SalaryBreakdownChartType
        {
            Pie,
            Bar
        }

        private enum BudgetBreakdownChartView
        {
            BudgetedSpend,
            ActualSpend,
            Expectations
        }

        private enum BudgetItemBreakdownChartView
        {
            Pie,
            Bar
        }

        private enum DailySpendChartView
        {
            Bar,
            Movement
        }

        private enum RecurringHistoryView
        {
            Table,
            BarGraph,
            Trend,
            BudgetVsActual
        }

        private sealed record BudgetIconOption(string Key, string Label, string Icon);

        private sealed record BudgetRuleDisplayRow(
            string? Name,
            string Providers,
            string? Category,
            string Description,
            string Label,
            IReadOnlyList<int> RuleIndexes);

        private sealed record BudgetRuleGroupSource(
            int Index,
            string? Name,
            string? Provider,
            string? Category,
            string? DescriptionValue,
            DescriptionMatchType? DescriptionMatchType);

        private sealed record BudgetRuleGroupKey(
            string Name,
            string Category,
            string DescriptionValue,
            DescriptionMatchType? DescriptionMatchType);

        private sealed record DailySpendPoint(DateTime Date, decimal Amount);

        private sealed record BudgetRecurringHistoryRow(
            DateTime Month,
            decimal BudgetAmount,
            decimal SpentAmount);

        private sealed record BudgetBreakdownItem(
            string Name,
            decimal Amount,
            decimal SpentAmount,
            int TransactionCount,
            bool IsSystemGenerated);
    }
}
