using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Features.Savings.Pages
{
    public partial class Savings
    {
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        /// <summary>Gets the exact owned goal to open from a confirmed change.</summary>
        [SupplyParameterFromQuery(Name = "goalId")]
        public int? LinkedGoalId { get; set; }

        /// <summary>Gets the exact target under the linked goal, when supplied.</summary>
        [SupplyParameterFromQuery(Name = "targetId")]
        public int? LinkedTargetId { get; set; }

        private int? _activeLinkedTargetId;
        private (int?, int?) _handledRecordLink;
        private bool _hasLoadedSavings;

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
        private const string AllAccountsValue = "";

        private readonly ApexCharts.ApexChartOptions<SavingsAllocationPoint> savingsAllocationChartOptions = CreateSavingsAllocationChartOptions();
        private readonly ApexCharts.ApexChartOptions<SavingsContributionPoint> savingsContributionChartOptions = CreateSavingsContributionChartOptions();

        private SavingsView activeView = SavingsView.Current;
        private ContributionPeriod contributionPeriod = ContributionPeriod.SixMonths;
        private DateTime? contributionFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        private DateTime? contributionToDate = DateTime.Today;
        private string selectedAccountNumber = AllAccountsValue;
        private string? goalListSearch;
        private string? goalName;
        private decimal? goalTargetAmount;
        private int? goalStartMonth = GetDefaultGoalStartMonth();
        private int? goalEndMonth = GetDefaultGoalEndMonth();
        private int? editingGoalId;
        private int? selectedGoalId;
        private int? editingTargetId;
        private string? targetAccountNumber;
        private string? targetName;
        private decimal? targetAmount;
        private int? targetMonth;
        private bool duplicateTargetForRemainingMonths;
        private bool isTargetDialogOpen;
        private bool wasTargetDialogOpen;
        private bool isGoalDialogOpen;
        private bool wasGoalDialogOpen;
        private bool isAllocationDialogOpen;
        private bool isDeleteTargetDialogOpen;
        private bool wasAllocationDialogOpen;
        private int? allocationTargetId;
        private bool commitAutomaticAllocation;
        private bool autoCommitAllocations;
        private bool showGoalMetrics = true;
        private bool isLoading;
        private bool isSavingAction;
        private string? errorMessage;
        private string? actionErrorMessage;
        private SavingsTarget? targetPendingDeletion;
        private Dictionary<int, decimal?> allocationAmounts = [];
        private IReadOnlyList<SavingsAccountInfo> savingsAccounts = [];
        private IReadOnlyList<SavingsGoal> savingsGoals = [];
        private IReadOnlyList<SavingsTarget> savingsTargets = [];
        private IReadOnlyList<SavingsContribution> savingsContributions = [];

        private bool IsAnyDialogOpen =>
            isTargetDialogOpen ||
            isAllocationDialogOpen ||
            isGoalDialogOpen ||
            isDeleteTargetDialogOpen;

        private IReadOnlyList<SavingsAccountInfo> VisibleSavingsAccounts => string.IsNullOrWhiteSpace(selectedAccountNumber)
            ? savingsAccounts
            : savingsAccounts
                .Where(account => string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase))
                .ToList();

        private IReadOnlyList<SavingsAllocationPoint> SavingsAllocationPoints => VisibleSavingsAccounts
            .Select(account => new SavingsAllocationPoint(account.DisplayName, account.CurrentBalance))
            .ToList();

        private IReadOnlyList<SavingsContribution> VisibleSavingsContributions => savingsContributions
            .Where(contribution =>
                string.IsNullOrWhiteSpace(selectedAccountNumber) ||
                string.Equals(contribution.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase))
            .ToList();

        private IReadOnlyList<SavingsContributionPoint> SavingsContributionPoints => BuildContributionPoints();

        private decimal TotalContributions => isLoading
            ? 0m
            : VisibleContributionsInPeriod.Sum(contribution => contribution.Amount);

        private bool IsContributionCustomDateRange => contributionPeriod == ContributionPeriod.Custom;

        private string ContributionPeriodLabel => contributionPeriod switch
        {
            ContributionPeriod.ThreeMonths => "Last 3 months",
            ContributionPeriod.SixMonths => "Last 6 months",
            ContributionPeriod.TwelveMonths => "Last 12 months",
            ContributionPeriod.AllTime => "All time",
            _ => BuildContributionCustomDateLabel()
        };

        private IReadOnlyList<SavingsContribution> VisibleContributionsInPeriod
        {
            get
            {
                var fromDate = GetContributionPeriodStart();
                var toDate = GetContributionPeriodEnd();
                return VisibleSavingsContributions
                    .Where(contribution => !fromDate.HasValue || contribution.Date.Date >= fromDate.Value.Date)
                    .Where(contribution => !toDate.HasValue || contribution.Date.Date <= toDate.Value.Date)
                    .ToList();
            }
        }

        private SavingsGoal? ActiveGoal => string.IsNullOrWhiteSpace(selectedAccountNumber)
            ? null
            : savingsGoals.FirstOrDefault(goal =>
                string.Equals(goal.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase) &&
                goal.Status == "In progress");

        private SavingsGoal? SelectedGoal =>
            VisibleAccountGoals.FirstOrDefault(goal => goal.Id == selectedGoalId) ??
            VisibleAccountGoals.FirstOrDefault();

        private IReadOnlyList<SavingsGoal> AccountGoals => savingsGoals
            .Where(goal =>
                string.IsNullOrWhiteSpace(selectedAccountNumber) ||
                string.Equals(goal.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(goal => goal.Status == "In progress")
            .ThenByDescending(goal => goal.CreatedAtUtc)
            .ToList();

        private IReadOnlyList<SavingsGoal> VisibleAccountGoals => AccountGoals
            .Where(MatchesGoalListSearch)
            .ToList();

        private IReadOnlyList<SavingsTarget> VisibleSavingsTargets => SelectedGoal?.Targets ?? [];

        private decimal TotalSavings => VisibleSavingsAccounts.Sum(account => account.CurrentBalance);

        private decimal TotalTargetAmount => VisibleSavingsTargets.Sum(target => target.TargetAmount);

        private decimal TotalTargetSaved => VisibleSavingsTargets.Sum(target => target.SavedAmount);

        private decimal UnallocatedGoalAmount => Math.Max(0m, (SelectedGoal?.TargetAmount ?? 0m) - TotalTargetAmount);

        private decimal AllocationBudget => SelectedGoal?.AllocationBudget ?? 0m;

        private decimal ManualAllocatedAmount => allocationAmounts.Values.Sum(amount => amount ?? 0m);

        private decimal RemainingAllocationAmount => Math.Max(0m, AllocationBudget - ManualAllocatedAmount);

        private bool IsIndividualTargetAllocation => allocationTargetId.HasValue;

        private IReadOnlyList<SavingsTarget> AllocationDialogTargets => SelectedGoal?.Targets
            .Where(target => !allocationTargetId.HasValue || target.Id == allocationTargetId.Value)
            .OrderBy(target => target.TargetAmount)
            .ThenBy(target => target.TargetDate)
            .ThenBy(target => target.CreatedAtUtc)
            .ThenBy(target => target.Name)
            .ToList() ?? [];

        private string AllocationDialogTitle => IsIndividualTargetAllocation
            ? "Allocate target"
            : "Allocate savings";

        private bool HasUnmetTargets => VisibleSavingsTargets.Any(target => target.SavedAmount < target.TargetAmount);

        private bool NeedsAllocation => CanManageTargets && AllocationBudget > 0m && HasUnmetTargets;

        private bool CanManageTargets => SelectedGoal?.Status == "In progress";

        private bool CanEditGoal =>
            SelectedGoal?.Status == "In progress" &&
            !SelectedGoal.CompletedAtUtc.HasValue;

        private bool CanCloseGoalEarly => SelectedGoal?.Status == "In progress" &&
            SelectedGoal.TargetAmount > 0m &&
            SelectedGoal.SavedAmount >= SelectedGoal.TargetAmount;

        private bool ShouldShowGoalPanel =>
            false;

        private bool IsGoalSaveDisabled =>
            isLoading ||
            isSavingAction ||
            GoalValidationMessage != null;

        private string? GoalValidationMessage
        {
            get
            {
                if (isLoading)
                {
                    return "Savings data is still loading.";
                }

                if (string.IsNullOrWhiteSpace(selectedAccountNumber))
                {
                    return "Select a savings account before creating a goal.";
                }

                if (string.IsNullOrWhiteSpace(goalName))
                {
                    return "Enter a name for this savings goal.";
                }

                if (goalTargetAmount is null or <= 0m)
                {
                    return "Enter a goal amount greater than zero.";
                }

                if (goalStartMonth is null || goalEndMonth is null)
                {
                    return "Select both a start month and a due month.";
                }

                if (goalStartMonth.Value > goalEndMonth.Value)
                {
                    return "The start month cannot be after the due month.";
                }

                if (GoalStartDate.Date < DateTime.Today)
                {
                    return "The start month cannot be in the past.";
                }

                if (GoalDueDate.Date < DateTime.Today)
                {
                    return "The due month cannot be in the past.";
                }

                return null;
            }
        }

        private IReadOnlyList<SavingsMetric> SavingsMetrics =>
        [
            new("Total savings", FormatCurrency(TotalSavings)),
            new("Savings accounts", VisibleSavingsAccounts.Count.ToString("N0", CultureInfo.InvariantCulture)),
            new("Goal progress", $"{GetOverallGoalProgress():0}%"),
            new("Still needed", FormatCurrency(Math.Max(0m, TotalTargetAmount - TotalTargetSaved)))
        ];

        private static string GetSavingsMetricIcon(string label)
        {
            return label switch
            {
                "Total savings" => Icons.Material.Rounded.AccountBalanceWallet,
                "Savings accounts" => Icons.Material.Rounded.AccountBalance,
                "Goal progress" => Icons.Material.Rounded.TrackChanges,
                _ => Icons.Material.Rounded.Layers
            };
        }

        private static string GetProviderName(string provider)
        {
            return FinancialProviders.Resolve(provider)?.Name ?? provider;
        }

        private string ActiveViewTitle => activeView switch
        {
            SavingsView.Goals => "Savings goals",
            SavingsView.Contributions => "Savings contributions",
            _ => "Current savings"
        };

        private bool IsSaveTargetDisabled =>
            isLoading ||
            isSavingAction ||
            TargetValidationMessage != null;

        private string? TargetValidationMessage
        {
            get
            {
                if (isLoading)
                {
                    return "Savings data is still loading.";
                }

                if (SelectedGoal == null)
                {
                    return "Select an in-progress savings goal before adding a target.";
                }

                if (SelectedGoal.Status != "In progress")
                {
                    return "Targets can only be added while the savings goal is in progress.";
                }

                if (string.IsNullOrWhiteSpace(targetAccountNumber))
                {
                    return "Select a savings account before adding a target.";
                }

                if (string.IsNullOrWhiteSpace(targetName))
                {
                    return "Enter a name for this savings target.";
                }

                if (targetAmount is null or <= 0m)
                {
                    return "Enter a target amount greater than zero.";
                }

                if (targetMonth is null)
                {
                    return "Select a target month.";
                }

                var targetDate = TargetDate;
                if (!targetDate.HasValue)
                {
                    return "Select a target month.";
                }

                if (targetDate.Value.Date < DateTime.Today)
                {
                    return "The target month cannot be in the past.";
                }

                if (targetDate.Value.Date < SelectedGoal.StartDate.Date)
                {
                    return "The target month must be within the goal period.";
                }

                if (targetDate.Value.Date > SelectedGoal.TargetDate.Date)
                {
                    return "The target month must be within the goal period.";
                }

                var targetMonths = GetTargetMonthsToSave();
                if (targetMonths.Any(IsTargetMonthOccupied))
                {
                    return "A target already exists in one of the selected months. Choose a different target month.";
                }

                var existingTargetsAmount = SelectedGoal.Targets
                    .Where(target => !editingTargetId.HasValue || target.Id != editingTargetId.Value)
                    .Sum(target => target.TargetAmount);
                if (existingTargetsAmount + (targetAmount.Value * targetMonths.Count) > SelectedGoal.TargetAmount)
                {
                    return "The selected target months exceed the goal amount.";
                }

                return null;
            }
        }

        private bool IsCommitAllocationDisabled =>
            isLoading ||
            isSavingAction ||
            SelectedGoal == null ||
            AllocationBudget <= 0m ||
            (!commitAutomaticAllocation && ManualAllocatedAmount <= 0m) ||
            ManualAllocatedAmount > AllocationBudget ||
            HasInvalidManualAllocation();

        private string TargetFormTitle => editingTargetId.HasValue ? "Update target" : "New target";

        private string TargetSaveButtonText => editingTargetId.HasValue ? "Update target" : "Add target";

        private DateTime? TargetDate => SelectedGoal == null || targetMonth is null
            ? null
            : new DateTime(
                SelectedGoal.TargetDate.Year,
                targetMonth.Value,
                DateTime.DaysInMonth(SelectedGoal.TargetDate.Year, targetMonth.Value));

        private IEnumerable<int> TargetMonths => SelectedGoal == null
            ? []
            : Enumerable.Range(
                SelectedGoal.StartDate.Month,
                SelectedGoal.TargetDate.Month - SelectedGoal.StartDate.Month + 1);

        private IReadOnlyList<int> GetTargetMonthsToSave()
        {
            if (targetMonth is null || SelectedGoal == null)
            {
                return [];
            }

            if (editingTargetId.HasValue || !duplicateTargetForRemainingMonths)
            {
                return [targetMonth.Value];
            }

            return Enumerable
                .Range(SelectedGoal.StartDate.Month, SelectedGoal.TargetDate.Month - SelectedGoal.StartDate.Month + 1)
                .ToList();
        }

        private bool IsTargetMonthInPast(int month)
        {
            return GetTargetDateForMonth(month) is { } date && date.Date < DateTime.Today;
        }

        private bool IsTargetMonthDisabled(int month)
        {
            return IsTargetMonthInPast(month) || IsTargetMonthOccupied(month);
        }

        private bool IsTargetMonthOccupied(int month)
        {
            return SelectedGoal?.Targets.Any(target =>
                (!editingTargetId.HasValue || target.Id != editingTargetId.Value) &&
                target.TargetDate.Year == SelectedGoal.TargetDate.Year &&
                target.TargetDate.Month == month) == true;
        }

        private DateTime? GetTargetDateForMonth(int month)
        {
            return SelectedGoal == null
                ? null
                : new DateTime(
                    SelectedGoal.TargetDate.Year,
                    month,
                    DateTime.DaysInMonth(SelectedGoal.TargetDate.Year, month));
        }

        private static int CurrentGoalYear => DateTime.Today.Year;

        private DateTime GoalStartDate => new(CurrentGoalYear, goalStartMonth ?? 1, 1);

        private DateTime GoalDueDate => new(
            CurrentGoalYear,
            goalEndMonth ?? 1,
            DateTime.DaysInMonth(CurrentGoalYear, goalEndMonth ?? 1));

        private static IEnumerable<int> GoalMonths => Enumerable.Range(1, 12);

        private static int? GetDefaultGoalStartMonth()
        {
            var today = DateTime.Today;
            var currentMonthStart = new DateTime(today.Year, today.Month, 1);

            if (currentMonthStart.Date >= today)
            {
                return today.Month;
            }

            return today.Month < 12 ? today.Month + 1 : null;
        }

        private static int? GetDefaultGoalEndMonth()
        {
            var startMonth = GetDefaultGoalStartMonth();
            return startMonth.HasValue ? Math.Min(startMonth.Value + 5, 12) : null;
        }

        private static bool IsGoalStartMonthInPast(int month)
        {
            return new DateTime(CurrentGoalYear, month, 1).Date < DateTime.Today;
        }

        private static bool IsGoalDueMonthInPast(int month)
        {
            return new DateTime(
                    CurrentGoalYear,
                    month,
                    DateTime.DaysInMonth(CurrentGoalYear, month))
                .Date < DateTime.Today;
        }

        private string GoalDialogTitle => editingGoalId.HasValue ? "Edit goal" : "New goal";

        private string GoalSaveButtonText => editingGoalId.HasValue ? "Save changes" : "Create goal";

        private string SelectedAccountLabel => savingsAccounts
            .FirstOrDefault(account => string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase)) is { } account
                ? $"{account.AccountNumber} - {account.DisplayName}"
                : "the selected savings account";

        protected override async Task OnParametersSetAsync()
        {
            var link = (LinkedGoalId, LinkedTargetId);
            if (!_hasLoadedSavings || link != _handledRecordLink)
            {
                _handledRecordLink = link;
                _hasLoadedSavings = true;
                _activeLinkedTargetId = null;
                await LoadSavingsAsync(applyRecordLink: true);
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            var wasAnyDialogOpen = wasTargetDialogOpen || wasAllocationDialogOpen || wasGoalDialogOpen;

            if (wasAnyDialogOpen == IsAnyDialogOpen &&
                wasTargetDialogOpen == isTargetDialogOpen &&
                wasGoalDialogOpen == isGoalDialogOpen &&
                wasAllocationDialogOpen == isAllocationDialogOpen)
            {
                return;
            }

            wasTargetDialogOpen = isTargetDialogOpen;
            wasGoalDialogOpen = isGoalDialogOpen;
            wasAllocationDialogOpen = isAllocationDialogOpen;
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

        private void SetActiveView(SavingsView view)
        {
            activeView = view;
        }

        private Task OnContributionPeriodChanged(ContributionPeriod value)
        {
            contributionPeriod = value;
            if (value == ContributionPeriod.Custom)
            {
                contributionFromDate ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
                contributionToDate ??= DateTime.Today;
            }

            return Task.CompletedTask;
        }

        private Task OnContributionFromDateChanged(DateTime? value)
        {
            contributionFromDate = value;
            contributionPeriod = ContributionPeriod.Custom;
            return Task.CompletedTask;
        }

        private Task OnContributionToDateChanged(DateTime? value)
        {
            contributionToDate = value;
            contributionPeriod = ContributionPeriod.Custom;
            return Task.CompletedTask;
        }

        private Task OnSelectedAccountChanged(string value)
        {
            selectedAccountNumber = value ?? AllAccountsValue;
            selectedGoalId = null;
            SyncSelectedGoal();
            ClearTargetForm();
            return Task.CompletedTask;
        }

        private void SelectGoal(int goalId)
        {
            _activeLinkedTargetId = null;
            selectedGoalId = goalId;
            ClearTargetForm();
            CloseAllocationDialog();
        }

        private void OnGoalListSearchChanged(ChangeEventArgs args)
        {
            goalListSearch = args.Value?.ToString();
            var visibleGoals = VisibleAccountGoals;
            if (visibleGoals.Count == 0)
            {
                selectedGoalId = null;
                ClearTargetForm();
                CloseAllocationDialog();
                return;
            }

            if (!selectedGoalId.HasValue || visibleGoals.All(goal => goal.Id != selectedGoalId.Value))
            {
                SelectGoal(visibleGoals[0].Id);
            }
        }

        private string GetGoalCardClass(SavingsGoal goal)
        {
            return goal.Id == SelectedGoal?.Id ? "selected" : string.Empty;
        }

        private string GetViewButtonClass(SavingsView view)
        {
            return activeView == view ? "active-view-button" : string.Empty;
        }

        private string GetSavingsWorkspaceClass()
        {
            return string.Empty;
        }

        private void ToggleGoalMetrics()
        {
            showGoalMetrics = !showGoalMetrics;
        }

        private void OpenGoalDialog()
        {
            if (string.IsNullOrWhiteSpace(selectedAccountNumber))
            {
                return;
            }

            goalName = null;
            goalTargetAmount = null;
            editingGoalId = null;
            goalStartMonth = GetDefaultGoalStartMonth();
            goalEndMonth = GetDefaultGoalEndMonth();
            actionErrorMessage = null;
            isGoalDialogOpen = true;
        }

        private void OpenEditGoalDialog()
        {
            if (!CanEditGoal || SelectedGoal == null)
            {
                return;
            }

            editingGoalId = SelectedGoal.Id;
            goalName = SelectedGoal.Name;
            goalTargetAmount = SelectedGoal.TargetAmount;
            goalStartMonth = SelectedGoal.StartDate.Month;
            goalEndMonth = SelectedGoal.TargetDate.Month;
            actionErrorMessage = null;
            isGoalDialogOpen = true;
        }

        private void CloseGoalDialog()
        {
            isGoalDialogOpen = false;
            editingGoalId = null;
            goalName = null;
            goalTargetAmount = null;
            goalStartMonth = GetDefaultGoalStartMonth();
            goalEndMonth = GetDefaultGoalEndMonth();
        }

        private void OpenAllocationDialog()
        {
            if (SelectedGoal == null)
            {
                return;
            }

            autoCommitAllocations = SelectedGoal.AutoCommitAllocations;
            allocationTargetId = null;
            commitAutomaticAllocation = false;
            allocationAmounts = GetDefaultManualAllocations(SelectedGoal);
            isAllocationDialogOpen = true;
        }

        private void OpenTargetAllocationDialog(SavingsTarget target)
        {
            if (!CanAllocateTarget(target) || SelectedGoal == null)
            {
                return;
            }

            var remainingTargetAmount = Math.Max(0m, target.TargetAmount - target.SavedAmount);
            autoCommitAllocations = SelectedGoal.AutoCommitAllocations;
            allocationTargetId = target.Id;
            commitAutomaticAllocation = false;
            allocationAmounts = new Dictionary<int, decimal?>
            {
                [target.Id] = Math.Min(AllocationBudget, remainingTargetAmount)
            };
            actionErrorMessage = null;
            isAllocationDialogOpen = true;
        }

        private void CloseAllocationDialog()
        {
            isAllocationDialogOpen = false;
            allocationTargetId = null;
            commitAutomaticAllocation = false;
            allocationAmounts = [];
        }

        private void UseAutomaticAllocation()
        {
            if (SelectedGoal == null)
            {
                return;
            }

            allocationAmounts = GetDefaultManualAllocations(SelectedGoal);
            commitAutomaticAllocation = true;
        }

        private decimal? GetAllocationAmount(int targetId)
        {
            return allocationAmounts.TryGetValue(targetId, out var amount) ? amount : null;
        }

        private void SetAllocationAmount(int targetId, decimal? amount)
        {
            allocationAmounts[targetId] = amount;
            commitAutomaticAllocation = false;
        }

        private bool CanAllocateTarget(SavingsTarget target)
        {
            return CanManageTargets &&
                AllocationBudget > 0m &&
                target.SavedAmount < target.TargetAmount;
        }

        private void OpenTargetDialog()
        {
            if (!CanManageTargets)
            {
                return;
            }

            ClearTargetForm();
            isTargetDialogOpen = true;
        }

        private async Task SaveGoal()
        {
            if (IsGoalSaveDisabled)
            {
                return;
            }

            await ExecuteSavingsActionAsync(async () =>
            {
                if (editingGoalId.HasValue)
                {
                    var request = new UpdateSavingsGoalRequest(
                        goalName!.Trim(),
                        goalTargetAmount!.Value,
                        GoalStartDate,
                        GoalDueDate);

                    await ZakaInsightsClient.PutAsync<UpdateSavingsGoalRequest, SavingsGoal>(
                        $"api/savings/goals/{editingGoalId.Value}",
                        request);
                }
                else
                {
                    var request = new CreateSavingsGoalRequest(
                        selectedAccountNumber,
                        goalName!.Trim(),
                        goalTargetAmount!.Value,
                        GoalStartDate,
                        GoalDueDate);

                    await ZakaInsightsClient.PostAsync<CreateSavingsGoalRequest, SavingsGoal>(
                        "api/savings/goals",
                        request);
                }

                editingGoalId = null;
                goalName = null;
                goalTargetAmount = null;
                goalStartMonth = GetDefaultGoalStartMonth();
                goalEndMonth = GetDefaultGoalEndMonth();
                isGoalDialogOpen = false;
                await LoadSavingsAsync();
            });
        }

        private async Task SaveTarget()
        {
            if (IsSaveTargetDisabled)
            {
                return;
            }

            await ExecuteSavingsActionAsync(async () =>
            {
                var targetDate = TargetDate!.Value;
                var request = new CreateSavingsTargetRequest(
                    SelectedGoal!.AccountNumber,
                    SelectedGoal.Id,
                    targetName!.Trim(),
                    targetAmount!.Value,
                    targetDate,
                    duplicateTargetForRemainingMonths);

                if (editingTargetId.HasValue)
                {
                    var updateRequest = new UpdateSavingsTargetRequest(
                        request.AccountNumber,
                        request.Name,
                        request.TargetAmount,
                        targetDate);

                    await ZakaInsightsClient.PutAsync<UpdateSavingsTargetRequest, SavingsTarget>(
                        $"api/savings/targets/{editingTargetId.Value}",
                        updateRequest);
                }
                else
                {
                    await ZakaInsightsClient.PostAsync<CreateSavingsTargetRequest, SavingsTarget>(
                        "api/savings/targets",
                        request);
                }

                ClearTargetForm();
                isTargetDialogOpen = false;

                await LoadSavingsAsync();
            });
        }

        private async Task CommitAllocation()
        {
            if (SelectedGoal == null || IsCommitAllocationDisabled)
            {
                return;
            }

            await ExecuteSavingsActionAsync(async () =>
            {
                var request = new CommitSavingsAllocationRequest(
                    commitAutomaticAllocation,
                    autoCommitAllocations,
                    allocationAmounts
                        .Where(item => (item.Value ?? 0m) > 0m)
                        .Select(item => new SavingsTargetAllocation(item.Key, item.Value!.Value))
                        .ToList());

                await ZakaInsightsClient.PostAsync<CommitSavingsAllocationRequest, SavingsGoal>(
                    $"api/savings/goals/{SelectedGoal.Id}/allocation-commits",
                    request);

                CloseAllocationDialog();
                await LoadSavingsAsync();
            });
        }

        private async Task CloseGoal()
        {
            if (!CanCloseGoalEarly || SelectedGoal == null || isSavingAction)
            {
                return;
            }

            await ExecuteSavingsActionAsync(async () =>
            {
                await ZakaInsightsClient.PostAsync<object, SavingsGoal>(
                    $"api/savings/goals/{SelectedGoal.Id}/close",
                    new { });

                await LoadSavingsAsync();
            });
        }

        private void EditTarget(SavingsTarget target)
        {
            editingTargetId = target.Id;
            targetAccountNumber = target.AccountNumber;
            targetName = target.Name;
            targetAmount = target.TargetAmount;
            targetMonth = target.TargetDate.Month;
            duplicateTargetForRemainingMonths = false;
            actionErrorMessage = null;
            isTargetDialogOpen = true;
        }

        private void OpenDeleteTargetDialog(SavingsTarget target)
        {
            targetPendingDeletion = target;
            actionErrorMessage = null;
            isDeleteTargetDialogOpen = true;
        }

        private void CloseDeleteTargetDialog()
        {
            isDeleteTargetDialogOpen = false;
            targetPendingDeletion = null;
            actionErrorMessage = null;
        }

        private async Task ConfirmDeleteTarget()
        {
            if (targetPendingDeletion == null || isSavingAction)
            {
                return;
            }

            await ExecuteSavingsActionAsync(async () =>
            {
                await ZakaInsightsClient.DeleteAsync($"api/savings/targets/{targetPendingDeletion.Id}");
                isDeleteTargetDialogOpen = false;
                targetPendingDeletion = null;
                ClearTargetForm();
                await LoadSavingsAsync();
            });
        }

        private async Task ExecuteSavingsActionAsync(Func<Task> action)
        {
            if (isSavingAction)
            {
                return;
            }

            isSavingAction = true;
            actionErrorMessage = null;

            try
            {
                await action();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isSavingAction = false;
            }
        }

        private void ClearTargetForm()
        {
            editingTargetId = null;
            targetAccountNumber = SelectedGoal?.AccountNumber ?? selectedAccountNumber;
            targetName = null;
            targetAmount = null;
            targetMonth = SelectedGoal?.TargetDate.Month;
            duplicateTargetForRemainingMonths = false;
        }

        private void CloseTargetDialog()
        {
            ClearTargetForm();
            isTargetDialogOpen = false;
        }

        public async ValueTask DisposeAsync()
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

        private async Task LoadSavingsAsync(bool applyRecordLink = false)
        {
            isLoading = true;
            errorMessage = null;
            actionErrorMessage = null;

            try
            {
                savingsAccounts = await ZakaInsightsClient.GetAsync<IReadOnlyList<SavingsAccountInfo>>("api/savings/accounts");
                savingsGoals = await ZakaInsightsClient.GetAsync<IReadOnlyList<SavingsGoal>>("api/savings/goals");
                savingsContributions = await ZakaInsightsClient.GetAsync<IReadOnlyList<SavingsContribution>>("api/savings/contributions");
                savingsTargets = savingsGoals.SelectMany(goal => goal.Targets).ToList();
                SyncSelectedAccounts();
                if (applyRecordLink && LinkedGoalId is int goalId)
                {
                    var target = savingsGoals.SingleOrDefault(goal => goal.Id == goalId);
                    if (target is null || LinkedTargetId is int targetId && target.Targets.All(item => item.Id != targetId))
                    {
                        activeView = SavingsView.Goals;
                        errorMessage = "This exact savings record is no longer available.";
                        return;
                    }

                    selectedAccountNumber = target.AccountNumber;
                    selectedGoalId = target.Id;
                    _activeLinkedTargetId = LinkedTargetId;
                    activeView = SavingsView.Goals;
                }
                else
                {
                    SyncSelectedGoal();
                }
            }
            catch (Exception ex)
            {
                savingsAccounts = [];
                savingsGoals = [];
                savingsTargets = [];
                savingsContributions = [];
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

        private void SyncSelectedGoal()
        {
            var goals = VisibleAccountGoals;
            if (goals.Count == 0)
            {
                selectedGoalId = null;
                return;
            }

            if (selectedGoalId.HasValue &&
                goals.Any(goal => goal.Id == selectedGoalId.Value))
            {
                return;
            }

            selectedGoalId = goals.First().Id;
        }

        private bool MatchesGoalListSearch(SavingsGoal goal)
        {
            if (string.IsNullOrWhiteSpace(goalListSearch))
            {
                return true;
            }

            var search = goalListSearch.Trim();
            return goal.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                goal.Status.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                goal.AccountNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                goal.AccountName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                FormatGoalTimeline(goal).Contains(search, StringComparison.OrdinalIgnoreCase);
        }

        private decimal GetOverallGoalProgress()
        {
            return TotalTargetAmount <= 0m ? 0m : Math.Min(100m, TotalTargetSaved / TotalTargetAmount * 100m);
        }

        private static decimal GetProgressPercentage(SavingsTarget target)
        {
            return target.TargetAmount <= 0m ? 0m : Math.Min(100m, target.SavedAmount / target.TargetAmount * 100m);
        }

        private static decimal GetGoalProgressPercentage(SavingsGoal goal)
        {
            return goal.TargetAmount <= 0m
                ? 0m
                : Math.Clamp(goal.SavedAmount / goal.TargetAmount * 100m, 0m, 100m);
        }

        private Dictionary<int, decimal?> GetDefaultManualAllocations(SavingsGoal goal)
        {
            var remainingBudget = goal.AllocationBudget;
            var allocations = new Dictionary<int, decimal?>();

            foreach (var target in goal.Targets
                         .OrderBy(target => target.TargetAmount)
                         .ThenBy(target => target.TargetDate)
                         .ThenBy(target => target.CreatedAtUtc)
                         .ThenBy(target => target.Name))
            {
                var remainingTargetAmount = Math.Max(0m, target.TargetAmount - target.SavedAmount);
                var allocation = remainingBudget <= 0m
                    ? 0m
                    : Math.Min(remainingBudget, remainingTargetAmount);

                allocations[target.Id] = allocation <= 0m ? null : allocation;
                remainingBudget -= allocation;
            }

            return allocations;
        }

        private bool HasInvalidManualAllocation()
        {
            if (SelectedGoal == null || commitAutomaticAllocation)
            {
                return false;
            }

            return SelectedGoal.Targets.Any(target =>
            {
                var amount = allocationAmounts.TryGetValue(target.Id, out var value) ? value ?? 0m : 0m;
                var remainingTargetAmount = target.TargetAmount - target.SavedAmount;

                return amount < 0m || amount > remainingTargetAmount;
            });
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

        private static ApexCharts.ApexChartOptions<SavingsContributionPoint> CreateSavingsContributionChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<SavingsContributionPoint>();
            options.Xaxis = new ApexCharts.XAxis
            {
                Title = new ApexCharts.AxisTitle
                {
                    Text = "Contribution period"
                }
            };
            options.Yaxis =
            [
                new ApexCharts.YAxis
                {
                    Title = new ApexCharts.AxisTitle
                    {
                        Text = "Contribution amount (R)"
                    }
                }
            ];

            return options;
        }

        private static ApexCharts.ApexChartOptions<SavingsAllocationPoint> CreateSavingsAllocationChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<SavingsAllocationPoint>();
            options.Colors = ["#4f8a67"];
            options.DataLabels = new ApexCharts.DataLabels
            {
                Enabled = false
            };
            options.PlotOptions = new ApexCharts.PlotOptions
            {
                Bar = new ApexCharts.PlotOptionsBar
                {
                    Horizontal = true,
                    BarHeight = "38%",
                    BorderRadius = 3
                }
            };
            options.Xaxis = new ApexCharts.XAxis
            {
                Title = new ApexCharts.AxisTitle
                {
                    Text = "Amount (R)"
                }
            };

            return options;
        }

        private static string FormatDate(DateTime value)
        {
            return value == default ? "-" : value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        }

        private IReadOnlyList<SavingsContributionPoint> BuildContributionPoints()
        {
            var contributions = VisibleContributionsInPeriod;
            if (contributions.Count == 0)
            {
                return [];
            }

            var firstMonth = GetContributionPeriodStart() is { } periodStart
                ? new DateTime(periodStart.Year, periodStart.Month, 1)
                : new DateTime(contributions.Min(contribution => contribution.Date).Year, contributions.Min(contribution => contribution.Date).Month, 1);
            var periodEnd = GetContributionPeriodEnd() ?? DateTime.Today;
            var lastMonth = new DateTime(periodEnd.Year, periodEnd.Month, 1);
            var totals = contributions
                .GroupBy(contribution => new DateTime(contribution.Date.Year, contribution.Date.Month, 1))
                .ToDictionary(group => group.Key, group => group.Sum(contribution => contribution.Amount));
            var points = new List<SavingsContributionPoint>();

            for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
            {
                points.Add(new SavingsContributionPoint(
                    month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    totals.GetValueOrDefault(month)));
            }

            return points;
        }

        private DateTime? GetContributionPeriodStart()
        {
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            return contributionPeriod switch
            {
                ContributionPeriod.ThreeMonths => currentMonth.AddMonths(-2),
                ContributionPeriod.SixMonths => currentMonth.AddMonths(-5),
                ContributionPeriod.TwelveMonths => currentMonth.AddMonths(-11),
                ContributionPeriod.Custom => contributionFromDate?.Date,
                _ => null
            };
        }

        private DateTime? GetContributionPeriodEnd()
        {
            return contributionPeriod == ContributionPeriod.Custom
                ? contributionToDate?.Date
                : DateTime.Today;
        }

        private string BuildContributionCustomDateLabel()
        {
            return (contributionFromDate, contributionToDate) switch
            {
                ({ } from, { } to) when from.Date == to.Date => FormatDate(from),
                ({ } from, { } to) => $"{FormatDate(from)} to {FormatDate(to)}",
                ({ } from, null) => $"From {FormatDate(from)}",
                (null, { } to) => $"Until {FormatDate(to)}",
                _ => "Custom date"
            };
        }

        private string GetContributionChartKey()
        {
            return $"{selectedAccountNumber}:{contributionPeriod}:{GetContributionPeriodStart():yyyy-MM-dd}:{GetContributionPeriodEnd():yyyy-MM-dd}";
        }

        private string GetAllocationChartKey()
        {
            return selectedAccountNumber;
        }

        private static string FormatGoalTimeline(SavingsGoal goal)
        {
            return goal.CompletedAtUtc.HasValue
                ? $"Completed {FormatDate(goal.CompletedAtUtc.Value)}"
                : $"From {FormatDate(goal.StartDate)} to {FormatDate(goal.TargetDate)}";
        }

        private static string GetGoalMonthName(int month)
        {
            return CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month);
        }

        private enum SavingsView
        {
            Current,
            Goals,
            Contributions
        }

        private enum ContributionPeriod
        {
            ThreeMonths,
            SixMonths,
            TwelveMonths,
            AllTime,
            Custom
        }

        private sealed record SavingsMetric(string Label, string Value);

        private sealed record SavingsAllocationPoint(string Name, decimal Amount);

        private sealed record SavingsContributionPoint(string Period, decimal Amount);
    }
}
