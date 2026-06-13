using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Features.Budgets.Pages
{
    public partial class Budgets : IAsyncDisposable
    {
        private const string EmptyValue = "";
        private const string CapitecProvider = "Capitec";
        private const string DiscoveryProvider = "Discovery";
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        private IReadOnlyList<Budget> budgets = [];
        private IReadOnlyList<BudgetRuleOptions> ruleOptions = [];
        private IReadOnlyList<TransactionCategory> transactionCategories = [];
        private IReadOnlyList<BudgetTransaction> budgetTransactions = [];
        private int? selectedBudgetId;
        private int? editingBudgetId;
        private int? selectedTransactionCategoryId;
        private string? budgetName;
        private decimal? budgetAmount;
        private DateTime? budgetFromDate = DateTime.Today.AddDays(1 - DateTime.Today.Day);
        private DateTime? budgetToDate = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1).AddDays(-1);
        private string? ruleProvider;
        private string? ruleCategory;
        private string? ruleDescription;
        private string? categorySearch;
        private string? descriptionSearch;
        private List<CreateBudgetRuleRequest> budgetRules = [];
        private BudgetBasis budgetBasis = BudgetBasis.CustomRules;
        private bool isLoading;
        private bool isLoadingTransactions;
        private bool isBudgetDialogOpen;
        private bool wasBudgetDialogOpen;
        private bool isCategoryDropdownOpen;
        private bool isDescriptionDropdownOpen;
        private bool showBudgetRules = true;
        private string? errorMessage;
        private string? actionErrorMessage;
        private BudgetDetailView budgetDetailView = BudgetDetailView.Transactions;

        private Budget? SelectedBudget => budgets.FirstOrDefault(budget => budget.Id == selectedBudgetId) ?? budgets.FirstOrDefault();

        private string BudgetDialogTitle => editingBudgetId.HasValue ? "Edit budget" : "New budget";

        private string BudgetSaveButtonText => editingBudgetId.HasValue ? "Update budget" : "Create budget";

        private bool IsCategoryBudget => budgetBasis == BudgetBasis.Category;

        private bool IsCustomRuleBudget => budgetBasis == BudgetBasis.CustomRules;

        private bool IsAddRuleDisabled =>
            !IsCustomRuleBudget ||
            string.IsNullOrWhiteSpace(ruleProvider) ||
            (string.IsNullOrWhiteSpace(ruleCategory) &&
                string.IsNullOrWhiteSpace(ruleDescription));

        private bool IsSaveBudgetDisabled =>
            isLoading ||
            string.IsNullOrWhiteSpace(budgetName) ||
            budgetAmount is null or <= 0m ||
            (IsCategoryBudget && !selectedTransactionCategoryId.HasValue) ||
            (IsCustomRuleBudget && budgetRules.Count == 0);

        private IReadOnlyList<string> CategoryOptions => ruleOptions
            .Where(option => string.Equals(option.Provider, ruleProvider, StringComparison.OrdinalIgnoreCase))
            .SelectMany(option => option.Categories)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category)
            .ToList();

        private IReadOnlyList<string> DescriptionOptions => ruleOptions
            .Where(option => string.Equals(option.Provider, ruleProvider, StringComparison.OrdinalIgnoreCase))
            .SelectMany(option => option.Descriptions)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(description => description)
            .ToList();

        private IReadOnlyList<string> FilteredCategoryOptions => FilterOptions(CategoryOptions, categorySearch).ToList();

        private IReadOnlyList<string> FilteredDescriptionOptions => FilterOptions(DescriptionOptions, descriptionSearch).ToList();

        private string BudgetDetailViewTitle => budgetDetailView == BudgetDetailView.Transactions
            ? "Contributing transactions"
            : "Daily spend";

        private IReadOnlyList<DailySpendPoint> DailySpendPoints => budgetTransactions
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

        protected override async Task OnInitializedAsync()
        {
            await LoadBudgetsAsync();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (wasBudgetDialogOpen == isBudgetDialogOpen)
            {
                return;
            }

            wasBudgetDialogOpen = isBudgetDialogOpen;
            try
            {
                await JsRuntime.InvokeVoidAsync(
                    "document.body.classList.toggle",
                    "modal-scroll-lock",
                    isBudgetDialogOpen);
            }
            catch
            {
                // Scroll locking is progressive enhancement; failures should not crash the page.
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (wasBudgetDialogOpen || isBudgetDialogOpen)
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

        private async Task LoadBudgetsAsync()
        {
            isLoading = true;
            errorMessage = null;
            actionErrorMessage = null;

            try
            {
                budgets = await ZakaInsightsClient.GetAsync<IReadOnlyList<Budget>>("api/budgets");
                selectedBudgetId ??= budgets.FirstOrDefault()?.Id;
                await LoadRuleOptionsAsync();
                await LoadTransactionCategoriesAsync();
                await LoadBudgetTransactionsAsync();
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

        private async Task LoadRuleOptionsAsync()
        {
            try
            {
                ruleOptions = await ZakaInsightsClient.PostAsync<object, IReadOnlyList<BudgetRuleOptions>>(
                    "api/budgets/rule-options",
                    new { });
            }
            catch (Exception ex)
            {
                ruleOptions = [];
                actionErrorMessage = $"Budget matching options could not be loaded. {ex.Message}";
            }
        }

        private async Task LoadTransactionCategoriesAsync()
        {
            try
            {
                transactionCategories = await ZakaInsightsClient
                    .GetAsync<IReadOnlyList<TransactionCategory>>("api/transaction-categories");
            }
            catch (Exception ex)
            {
                transactionCategories = [];
                actionErrorMessage = $"Transaction categories could not be loaded. {ex.Message}";
            }
        }

        private async Task LoadBudgetTransactionsAsync()
        {
            if (SelectedBudget == null)
            {
                budgetTransactions = [];
                return;
            }

            isLoadingTransactions = true;
            try
            {
                budgetTransactions = await ZakaInsightsClient.GetAsync<IReadOnlyList<BudgetTransaction>>(
                    $"api/budgets/{SelectedBudget.Id}/transactions");
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
                budgetTransactions = [];
            }
            finally
            {
                isLoadingTransactions = false;
            }
        }

        private async Task SelectBudget(int budgetId)
        {
            selectedBudgetId = budgetId;
            actionErrorMessage = null;
            await LoadBudgetTransactionsAsync();
        }

        private void SetBudgetDetailView(BudgetDetailView view)
        {
            budgetDetailView = view;
        }

        private void OpenCreateDialog()
        {
            editingBudgetId = null;
            budgetName = null;
            budgetAmount = null;
            budgetFromDate = DateTime.Today.AddDays(1 - DateTime.Today.Day);
            budgetToDate = DateTime.Today.AddDays(1 - DateTime.Today.Day).AddMonths(1).AddDays(-1);
            selectedTransactionCategoryId = null;
            budgetRules = [];
            budgetBasis = BudgetBasis.CustomRules;
            ClearRuleForm();
            actionErrorMessage = null;
            isBudgetDialogOpen = true;
        }

        private void OpenEditDialog()
        {
            if (SelectedBudget == null)
            {
                return;
            }

            editingBudgetId = SelectedBudget.Id;
            budgetName = SelectedBudget.Name;
            budgetAmount = SelectedBudget.Amount;
            budgetFromDate = SelectedBudget.FromDate;
            budgetToDate = SelectedBudget.ToDate;
            selectedTransactionCategoryId = SelectedBudget.TransactionCategoryId;
            budgetBasis = selectedTransactionCategoryId.HasValue
                ? BudgetBasis.Category
                : BudgetBasis.CustomRules;
            budgetRules = IsCategoryBudget
                ? []
                : SelectedBudget.Rules
                    .Select(rule => new CreateBudgetRuleRequest(rule.Provider, rule.Category, rule.DescriptionContains))
                    .ToList();
            ClearRuleForm();
            actionErrorMessage = null;
            isBudgetDialogOpen = true;
        }

        private void CloseBudgetDialog()
        {
            isBudgetDialogOpen = false;
            editingBudgetId = null;
            selectedTransactionCategoryId = null;
            budgetBasis = BudgetBasis.CustomRules;
            actionErrorMessage = null;
            ClearRuleForm();
        }

        private void AddRule()
        {
            if (IsAddRuleDisabled)
            {
                return;
            }

            budgetRules.Add(new CreateBudgetRuleRequest(
                Clean(ruleProvider),
                Clean(ruleCategory),
                Clean(ruleDescription)));

            selectedTransactionCategoryId = null;
            budgetBasis = BudgetBasis.CustomRules;
            ClearRuleForm();
        }

        private void OnBudgetBasisChanged(BudgetBasis basis)
        {
            budgetBasis = basis;
            actionErrorMessage = null;
            ClearRuleForm();

            if (IsCategoryBudget)
            {
                budgetRules = [];
                return;
            }

            selectedTransactionCategoryId = null;
        }

        private void OnBudgetCategoryChanged(int? categoryId)
        {
            selectedTransactionCategoryId = categoryId;

            if (selectedTransactionCategoryId.HasValue)
            {
                budgetRules = [];
                ClearRuleForm();
            }
        }

        private void RemoveRule(CreateBudgetRuleRequest rule)
        {
            budgetRules.Remove(rule);
        }

        private async Task SaveBudget()
        {
            await ExecuteBudgetActionAsync(async () =>
            {
                var transactionCategoryId = IsCategoryBudget ? selectedTransactionCategoryId : null;
                var rules = IsCustomRuleBudget ? budgetRules : [];

                if (editingBudgetId.HasValue)
                {
                    var request = new UpdateBudgetRequest(
                        budgetName?.Trim() ?? string.Empty,
                        budgetAmount ?? 0m,
                        budgetFromDate,
                        budgetToDate,
                        transactionCategoryId,
                        rules);

                    var budget = await ZakaInsightsClient.PutAsync<UpdateBudgetRequest, Budget>(
                        $"api/budgets/{editingBudgetId.Value}",
                        request);
                    selectedBudgetId = budget.Id;
                }
                else
                {
                    var request = new CreateBudgetRequest(
                        budgetName?.Trim() ?? string.Empty,
                        budgetAmount ?? 0m,
                        budgetFromDate,
                        budgetToDate,
                        transactionCategoryId,
                        rules);

                    var budget = await ZakaInsightsClient.PostAsync<CreateBudgetRequest, Budget>(
                        "api/budgets",
                        request);
                    selectedBudgetId = budget.Id;
                }

                isBudgetDialogOpen = false;
                await LoadBudgetsAsync();
            });
        }

        private async Task DeleteSelectedBudget()
        {
            if (SelectedBudget == null)
            {
                return;
            }

            await ExecuteBudgetActionAsync(async () =>
            {
                await ZakaInsightsClient.DeleteAsync($"api/budgets/{SelectedBudget.Id}");
                selectedBudgetId = null;
                await LoadBudgetsAsync();
            });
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

        private string GetBudgetCardClass(Budget budget)
        {
            return budget.Id == SelectedBudget?.Id ? "selected" : string.Empty;
        }

        private string GetBudgetViewButtonClass(BudgetDetailView view)
        {
            return budgetDetailView == view ? "active-view-button" : string.Empty;
        }

        private string GetBudgetBasisButtonClass(BudgetBasis basis)
        {
            return budgetBasis == basis ? "active-view-button" : string.Empty;
        }

        private void ToggleBudgetRules()
        {
            showBudgetRules = !showBudgetRules;
        }

        private static decimal GetBudgetProgress(Budget budget)
        {
            if (budget.Amount <= 0m)
            {
                return 0m;
            }

            return Math.Min(100m, Math.Max(0m, budget.SpentAmount / budget.Amount * 100m));
        }

        private static string GetBudgetPeriodLabel(Budget budget)
        {
            return (budget.FromDate, budget.ToDate) switch
            {
                ({ } from, { } to) => $"{FormatDate(from)} - {FormatDate(to)}",
                ({ } from, null) => $"From {FormatDate(from)}",
                (null, { } to) => $"Until {FormatDate(to)}",
                _ => "All imported transactions"
            };
        }

        private static string GetRuleLabel(BudgetRule rule)
        {
            return GetRuleLabel(new CreateBudgetRuleRequest(rule.Provider, rule.Category, rule.DescriptionContains));
        }

        private static string FormatRuleProvider(BudgetRule rule)
        {
            return string.IsNullOrWhiteSpace(rule.Provider) ? "All providers" : rule.Provider;
        }

        private static string FormatRuleMatch(BudgetRule rule)
        {
            return (string.IsNullOrWhiteSpace(rule.Category), string.IsNullOrWhiteSpace(rule.DescriptionContains)) switch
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
                string.IsNullOrWhiteSpace(rule.DescriptionContains) ? null : $"contains \"{rule.DescriptionContains}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            return string.Join(" + ", parts);
        }

        private static string GetRuleLabel(CreateBudgetRuleRequest rule)
        {
            var parts = new[]
            {
                string.IsNullOrWhiteSpace(rule.Provider) ? null : rule.Provider,
                string.IsNullOrWhiteSpace(rule.Category) ? null : rule.Category,
                string.IsNullOrWhiteSpace(rule.DescriptionContains) ? null : $"contains \"{rule.DescriptionContains}\""
            }.Where(part => !string.IsNullOrWhiteSpace(part));

            return string.Join(" + ", parts);
        }

        private static string FormatCurrency(decimal amount)
        {
            return amount.ToString("C", CurrencyCulture);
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

        private static string FormatDate(DateTime date)
        {
            return date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private static string FormatShortDate(DateTime date)
        {
            return date.ToString("dd MMM", CultureInfo.InvariantCulture);
        }

        private void ClearRuleForm()
        {
            ruleProvider = null;
            ruleCategory = null;
            ruleDescription = null;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
            isDescriptionDropdownOpen = false;
        }

        private Task OnRuleProviderChanged(string value)
        {
            ruleProvider = Clean(value);
            ruleCategory = null;
            ruleDescription = null;
            categorySearch = null;
            descriptionSearch = null;
            isCategoryDropdownOpen = false;
            isDescriptionDropdownOpen = false;
            return Task.CompletedTask;
        }

        private void ToggleCategoryDropdown()
        {
            if (string.IsNullOrWhiteSpace(ruleProvider))
            {
                return;
            }

            isCategoryDropdownOpen = !isCategoryDropdownOpen;
            isDescriptionDropdownOpen = false;
        }

        private void ToggleDescriptionDropdown()
        {
            if (string.IsNullOrWhiteSpace(ruleProvider))
            {
                return;
            }

            isDescriptionDropdownOpen = !isDescriptionDropdownOpen;
            isCategoryDropdownOpen = false;
        }

        private void SelectCategory(string category)
        {
            ruleCategory = category;
            categorySearch = null;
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

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private enum BudgetDetailView
        {
            Transactions,
            DailySpend
        }

        private enum BudgetBasis
        {
            CustomRules,
            Category
        }

        private sealed record DailySpendPoint(DateTime Date, decimal Amount);
    }
}
