using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Accounts.Services;
using KMLabs.ZakaInsights.Web.Shared.Charts;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Accounts.Pages
{
    public partial class Accounts
    {
        private enum AccountLowerView
        {
            StatementHistory,
            Utilization
        }

        private const string AllFilterValue = "";
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IAccountsFilterState FilterState { get; set; } = default!;

        private IReadOnlyList<ZInAccount> accounts = [];
        private string providerFilter = AllFilterValue;
        private ZInAccountKind? accountTypeFilter;
        private string? selectedProvider;
        private string? selectedAccountNumber;
        private string? accountName;
        private string? errorMessage;
        private string? actionErrorMessage;
        private bool isLoading;
        private bool isSaving;
        private bool isEditDialogOpen;
        private bool isDeleteDialogOpen;
        private bool isDeleting;
        private bool showFilters;
        private bool isLoadingUtilization;
        private bool isSavingUtilizationTarget;
        private decimal? utilizationTargetPercent;
        private string? utilizationErrorMessage;
        private ZInCreditUtilization? creditUtilization;
        private AccountLowerView lowerView;
        private readonly ApexCharts.ApexChartOptions<ZInCreditUtilizationPoint> utilizationChartOptions =
            CreateUtilizationChartOptions();

        private static IReadOnlyList<FinancialProvider> ProviderOptions => FinancialProviders.All;

        private IReadOnlyList<ZInAccount> FilteredAccounts => accounts
            .Where(account => string.IsNullOrWhiteSpace(providerFilter) ||
                string.Equals(account.Provider, providerFilter, StringComparison.OrdinalIgnoreCase))
            .Where(account => accountTypeFilter == null || account.Kind == accountTypeFilter)
            .OrderBy(account => GetProviderName(account.Provider))
            .ThenBy(account => account.Name)
            .ThenBy(account => account.AccountNumber)
            .ToList();

        private ZInAccount? SelectedAccount => accounts.FirstOrDefault(account =>
            string.Equals(account.Provider, selectedProvider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase));

        private bool IsSaveDisabled => isSaving || string.IsNullOrWhiteSpace(accountName);

        protected override async Task OnInitializedAsync()
        {
            RestoreFilterState();
            await LoadAccountsAsync();
        }

        private async Task LoadAccountsAsync()
        {
            isLoading = true;
            errorMessage = null;
            try
            {
                accounts = await ZakaInsightsClient.GetAsync<IReadOnlyList<ZInAccount>>("api/financial-data/accounts");
                EnsureSelection();
            }
            catch (Exception ex)
            {
                accounts = [];
                errorMessage = ex.Message;
            }
            finally
            {
                isLoading = false;
            }
        }

        private void OnProviderFilterChanged(string value)
        {
            providerFilter = value ?? AllFilterValue;
            CaptureFilterState();
            EnsureFilteredSelection();
        }

        private void OnAccountTypeFilterChanged(ZInAccountKind? value)
        {
            accountTypeFilter = value;
            CaptureFilterState();
            EnsureFilteredSelection();
        }

        private void ToggleFilters()
        {
            showFilters = !showFilters;
            CaptureFilterState();
        }

        private void RestoreFilterState()
        {
            var snapshot = FilterState.Snapshot;
            if (snapshot == null) return;

            providerFilter = snapshot.Provider;
            accountTypeFilter = snapshot.AccountType;
            showFilters = snapshot.FiltersExpanded;
        }

        private void CaptureFilterState()
        {
            FilterState.Snapshot = new AccountsFilterSnapshot(providerFilter, accountTypeFilter, showFilters);
        }

        private async Task SelectAccountAsync(ZInAccount account)
        {
            selectedProvider = account.Provider;
            selectedAccountNumber = account.AccountNumber;
            creditUtilization = null;
            utilizationErrorMessage = null;
            if (account.Kind != ZInAccountKind.Credit)
                lowerView = AccountLowerView.StatementHistory;
            else if (lowerView == AccountLowerView.Utilization)
                await LoadCreditUtilizationAsync();
        }

        private async Task SetLowerViewAsync(AccountLowerView view)
        {
            lowerView = view;
            if (view == AccountLowerView.Utilization)
                await LoadCreditUtilizationAsync();
        }

        private async Task LoadCreditUtilizationAsync()
        {
            if (SelectedAccount?.Kind != ZInAccountKind.Credit) return;
            isLoadingUtilization = true;
            utilizationErrorMessage = null;
            try
            {
                var provider = Uri.EscapeDataString(SelectedAccount.Provider);
                var accountNumber = Uri.EscapeDataString(SelectedAccount.AccountNumber);
                creditUtilization = await ZakaInsightsClient.GetAsync<ZInCreditUtilization>(
                    $"api/financial-data/providers/{provider}/accounts/{accountNumber}/credit-utilization");
                utilizationTargetPercent = creditUtilization.TargetPercent;
            }
            catch (Exception ex)
            {
                utilizationErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingUtilization = false;
            }
        }

        private async Task SaveUtilizationTargetAsync()
        {
            if (SelectedAccount == null || !utilizationTargetPercent.HasValue || isSavingUtilizationTarget) return;
            isSavingUtilizationTarget = true;
            utilizationErrorMessage = null;
            try
            {
                var provider = Uri.EscapeDataString(SelectedAccount.Provider);
                var accountNumber = Uri.EscapeDataString(SelectedAccount.AccountNumber);
                creditUtilization = await ZakaInsightsClient.PutAsync<UpdateZInUtilizationTargetRequest, ZInCreditUtilization>(
                    $"api/financial-data/providers/{provider}/accounts/{accountNumber}/credit-utilization-target",
                    new UpdateZInUtilizationTargetRequest(utilizationTargetPercent.Value));
                utilizationTargetPercent = creditUtilization.TargetPercent;
            }
            catch (Exception ex)
            {
                utilizationErrorMessage = ex.Message;
            }
            finally
            {
                isSavingUtilizationTarget = false;
            }
        }

        private decimal CurrentUtilizedAmount => creditUtilization?.Points.LastOrDefault()?.UtilizedAmount ?? 0m;

        private string FormatCurrentUtilizationPercent()
        {
            var creditLimit = creditUtilization?.CreditLimit ?? 0m;
            return creditLimit > 0m
                ? $"{CurrentUtilizedAmount / creditLimit * 100m:N1}%"
                : "Not available";
        }

        private static string FormatUtilizationTarget(decimal? value) =>
            value.HasValue ? $"{value.Value:N1}%" : "Not set";

        private bool IsSelected(ZInAccount account) =>
            string.Equals(account.Provider, selectedProvider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase);

        private void OpenEditDialog()
        {
            if (SelectedAccount == null) return;
            accountName = SelectedAccount.Name;
            actionErrorMessage = null;
            isEditDialogOpen = true;
        }

        private void CloseEditDialog()
        {
            isEditDialogOpen = false;
            actionErrorMessage = null;
        }

        private void OpenDeleteDialog()
        {
            actionErrorMessage = null;
            isDeleteDialogOpen = true;
        }

        private void CloseDeleteDialog()
        {
            isDeleteDialogOpen = false;
            actionErrorMessage = null;
        }

        private async Task DeleteAccountAsync()
        {
            if (SelectedAccount == null || isDeleting) return;

            isDeleting = true;
            actionErrorMessage = null;
            try
            {
                var provider = Uri.EscapeDataString(SelectedAccount.Provider);
                var accountNumber = Uri.EscapeDataString(SelectedAccount.AccountNumber);
                await ZakaInsightsClient.DeleteAsync($"api/financial-data/providers/{provider}/accounts/{accountNumber}");
                isDeleteDialogOpen = false;
                selectedProvider = null;
                selectedAccountNumber = null;
                await LoadAccountsAsync();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isDeleting = false;
            }
        }

        private async Task SaveAccountAsync()
        {
            if (SelectedAccount == null || IsSaveDisabled) return;
            isSaving = true;
            actionErrorMessage = null;
            try
            {
                var provider = Uri.EscapeDataString(SelectedAccount.Provider);
                var accountNumber = Uri.EscapeDataString(SelectedAccount.AccountNumber);
                var updated = await ZakaInsightsClient.PutAsync<UpdateZInAccountRequest, ZInAccount>(
                    $"api/financial-data/providers/{provider}/accounts/{accountNumber}",
                    new UpdateZInAccountRequest(accountName!.Trim()));

                selectedProvider = updated.Provider;
                selectedAccountNumber = updated.AccountNumber;
                await LoadAccountsAsync();
                isEditDialogOpen = false;
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isSaving = false;
            }
        }

        private void EnsureSelection()
        {
            if (SelectedAccount != null) return;
            var first = accounts.FirstOrDefault();
            selectedProvider = first?.Provider;
            selectedAccountNumber = first?.AccountNumber;
        }

        private void EnsureFilteredSelection()
        {
            if (SelectedAccount != null && FilteredAccounts.Any(IsSelected)) return;
            var first = FilteredAccounts.FirstOrDefault();
            selectedProvider = first?.Provider;
            selectedAccountNumber = first?.AccountNumber;
        }

        private static string GetProviderName(string provider) => FinancialProviders.Resolve(provider)?.Name ?? provider;

        private static string GetAccountTypeLabel(ZInAccountKind kind)
        {
            return kind switch
            {
                ZInAccountKind.Credit => "Credit",
                ZInAccountKind.Savings => "Savings",
                _ => "Transactional"
            };
        }

        private static string FormatMoney(decimal? value) => value.HasValue ? $"R{value.Value:N2}" : "Not available";

        private static string FormatDate(DateTime? value) => value.HasValue ? value.Value.ToString("dd MMM yyyy") : "Not available";

        private static string FormatPercent(decimal? value) => value.HasValue ? $"{value.Value:N2}%" : "Not available";

        private static string FormatDays(int? value) => value.HasValue ? $"{value.Value} days" : "Not applicable";

        private static string FormatStatementMonth(DateTime? value) =>
            value.HasValue ? value.Value.ToString("MMMM yyyy") : "Not available";

        private static ApexCharts.ApexChartOptions<ZInCreditUtilizationPoint> CreateUtilizationChartOptions()
        {
            var options = ZakaApexChartOptions.Currency<ZInCreditUtilizationPoint>();
            options.Xaxis = new ApexCharts.XAxis
            {
                Type = ApexCharts.XAxisType.Datetime,
                Labels = new ApexCharts.XAxisLabels
                {
                    Format = "dd MMM",
                    DatetimeUTC = false
                }
            };
            options.Tooltip!.X = new ApexCharts.TooltipX
            {
                Format = "dd MMM yyyy"
            };

            return options;
        }
    }
}
