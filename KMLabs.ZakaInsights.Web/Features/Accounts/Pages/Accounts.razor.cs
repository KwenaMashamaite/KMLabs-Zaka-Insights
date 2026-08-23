using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Accounts.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;

namespace KMLabs.ZakaInsights.Web.Features.Accounts.Pages
{
    public partial class Accounts
    {
        private enum AccountsWorkspaceView
        {
            Accounts,
            Utilization
        }

        private enum CreditUtilizationPeriod
        {
            ThreeMonths,
            SixMonths,
            TwelveMonths,
            Custom
        }

        private const string AllFilterValue = "";
        private const string StatementViewerId = "statement-document-viewer";
        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IAccountsFilterState FilterState { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        private IJSRuntime Js { get; set; } = default!;

        private IReadOnlyList<ZInAccount> accounts = [];
        private string providerFilter = AllFilterValue;
        private ZInAccountKind? accountTypeFilter;
        private string? selectedProvider;
        private string? selectedAccountNumber;
        private string? accountListSearch;
        private string? accountName;
        private string? errorMessage;
        private string? actionErrorMessage;
        private bool isLoading;
        private bool isSaving;
        private bool isEditDialogOpen;
        private bool isDeleteDialogOpen;
        private bool isDeleteStatementDialogOpen;
        private bool isDeleting;
        private bool isDeletingStatement;
        private bool isStatementDocumentDialogOpen;
        private bool isLoadingStatementDocument;
        private bool showFilters;
        private bool isLoadingUtilization;
        private string? utilizationErrorMessage;
        private DateTime? statementPendingDeletion;
        private ZInStatementHistory? selectedStatementDocument;
        private ZInCreditUtilization? combinedCreditUtilization;
        private AccountsWorkspaceView workspaceView;
        private CreditUtilizationPeriod utilizationPeriod = CreditUtilizationPeriod.SixMonths;
        private DateTime? utilizationFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        private DateTime? utilizationToDate = DateTime.Today;
        private ApexCharts.ApexChartOptions<MonthlyCreditUtilizationPoint> utilizationChartOptions =>
            CreateUtilizationChartOptions(UtilizationChartCreditLimit);

        private static IReadOnlyList<FinancialProvider> ProviderOptions => FinancialProviders.All;

        private IReadOnlyList<ZInAccount> FilteredAccounts => accounts
            .Where(account => string.IsNullOrWhiteSpace(providerFilter) ||
                string.Equals(account.Provider, providerFilter, StringComparison.OrdinalIgnoreCase))
            .Where(account => accountTypeFilter == null || account.Kind == accountTypeFilter)
            .OrderBy(account => GetProviderName(account.Provider))
            .ThenBy(account => account.Name)
            .ThenBy(account => account.AccountNumber)
            .ToList();

        private IReadOnlyList<ZInAccount> VisibleAccounts => string.IsNullOrWhiteSpace(accountListSearch)
            ? FilteredAccounts
            : FilteredAccounts
                .Where(account =>
                    account.Name.Contains(accountListSearch, StringComparison.OrdinalIgnoreCase) ||
                    account.AccountNumber.Contains(accountListSearch, StringComparison.OrdinalIgnoreCase) ||
                    GetProviderName(account.Provider).Contains(accountListSearch, StringComparison.OrdinalIgnoreCase) ||
                    GetAccountTypeLabel(account.Kind).Contains(accountListSearch, StringComparison.OrdinalIgnoreCase))
                .ToList();

        private ZInAccount? SelectedAccount => accounts.FirstOrDefault(account =>
            string.Equals(account.Provider, selectedProvider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(account.AccountNumber, selectedAccountNumber, StringComparison.OrdinalIgnoreCase));

        private IReadOnlyList<ZInStatementHistory> SelectedStatementHistory =>
            SelectedAccount?.StatementHistory is { Count: > 0 } history
                ? history
                : SelectedAccount?.StatementMonths
                    .Select(month => new ZInStatementHistory(month, month))
                    .ToList() ?? [];

        private IReadOnlyList<ZInAccount> FilteredCreditAccounts => FilteredAccounts
            .Where(account => account.Kind == ZInAccountKind.Credit)
            .ToList();

        private string CombinedCreditSelectionKey => string.Join(
            "|",
            FilteredCreditAccounts.Select(account => $"{account.Provider}:{account.AccountNumber}")) +
            $":{utilizationPeriod}:{utilizationFromDate:O}:{utilizationToDate:O}";

        private IReadOnlyList<ZInCreditUtilizationPoint> VisibleUtilizationPoints => combinedCreditUtilization?.Points
            .Where(point => !GetUtilizationPeriodStart().HasValue || point.Date.Date >= GetUtilizationPeriodStart()!.Value)
            .Where(point => !GetUtilizationPeriodEnd().HasValue || point.Date.Date <= GetUtilizationPeriodEnd()!.Value)
            .OrderBy(point => point.Date)
            .ToList() ?? [];

        private IReadOnlyList<MonthlyCreditUtilizationPoint> MonthlyUtilizationPoints => VisibleUtilizationPoints
            .GroupBy(point => new DateTime(point.Date.Year, point.Date.Month, 1))
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var latestPoint = group.OrderBy(point => point.Date).Last();
                var utilizationPercent = latestPoint.CreditLimit > 0m
                    ? latestPoint.UtilizedAmount / latestPoint.CreditLimit * 100m
                    : 0m;

                return new MonthlyCreditUtilizationPoint(
                    group.Key,
                    utilizationPercent,
                    latestPoint.UtilizedAmount,
                    latestPoint.CreditLimit);
            })
            .ToList();

        private bool IsUtilizationCustomDateRange => utilizationPeriod == CreditUtilizationPeriod.Custom;

        private decimal UtilizationChartCreditLimit => combinedCreditUtilization?.CreditLimit ?? 0m;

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

        private async Task OnProviderFilterChanged(string value)
        {
            providerFilter = value ?? AllFilterValue;
            CaptureFilterState();
            EnsureFilteredSelection();
            if (workspaceView == AccountsWorkspaceView.Utilization)
                await LoadCombinedCreditUtilizationAsync();
        }

        private async Task OnAccountTypeFilterChanged(ZInAccountKind? value)
        {
            accountTypeFilter = value;
            CaptureFilterState();
            EnsureFilteredSelection();
            if (value != ZInAccountKind.Credit)
            {
                workspaceView = AccountsWorkspaceView.Accounts;
                combinedCreditUtilization = null;
                utilizationErrorMessage = null;
            }
            else if (workspaceView == AccountsWorkspaceView.Utilization)
            {
                await LoadCombinedCreditUtilizationAsync();
            }
        }

        private void ToggleFilters()
        {
            showFilters = !showFilters;
            CaptureFilterState();
        }

        private void OnAccountSearchChanged(ChangeEventArgs args)
        {
            accountListSearch = args.Value?.ToString();
            EnsureFilteredSelection();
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
            await Task.CompletedTask;
        }

        private void ViewStatementTransactions(DateTime statementMonth)
        {
            if (SelectedAccount == null)
            {
                return;
            }

            var monthStart = new DateTime(statementMonth.Year, statementMonth.Month, 1);
            var monthEnd = new DateTime(
                statementMonth.Year,
                statementMonth.Month,
                DateTime.DaysInMonth(statementMonth.Year, statementMonth.Month));

            var query = new Dictionary<string, object?>
            {
                ["view"] = "transactions",
                ["provider"] = SelectedAccount.Provider,
                ["account"] = SelectedAccount.AccountNumber,
                ["from"] = monthStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["to"] = monthEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };

            NavigationManager.NavigateTo(NavigationManager.GetUriWithQueryParameters("/transactions", query));
        }

        private async Task ViewStatementDocumentAsync(ZInStatementHistory statement)
        {
            if (statement.DocumentId is not { } documentId)
            {
                return;
            }

            selectedStatementDocument = statement;
            isStatementDocumentDialogOpen = true;
            isLoadingStatementDocument = true;
            actionErrorMessage = null;

            try
            {
                var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}");
                await Js.InvokeVoidAsync("zakaDocuments.show", StatementViewerId, content, "application/pdf");
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isLoadingStatementDocument = false;
            }
        }

        private async Task DownloadStatementDocumentAsync(ZInStatementHistory statement)
        {
            if (statement.DocumentId is not { } documentId)
            {
                return;
            }

            try
            {
                var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}?download=true");
                var fileName = $"Statement_{statement.Month:MMMM_yyyy}.pdf";
                await Js.InvokeVoidAsync("zakaDocuments.download", content, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
        }

        private async Task CloseStatementDocumentDialogAsync()
        {
            isStatementDocumentDialogOpen = false;
            selectedStatementDocument = null;
            actionErrorMessage = null;
            try
            {
                await Js.InvokeVoidAsync("zakaDocuments.release", StatementViewerId);
            }
            catch (JSDisconnectedException)
            {
            }
        }

        private async Task SetWorkspaceViewAsync(AccountsWorkspaceView view)
        {
            workspaceView = view;
            if (view == AccountsWorkspaceView.Utilization)
                await LoadCombinedCreditUtilizationAsync();
        }

        private async Task LoadCombinedCreditUtilizationAsync()
        {
            if (FilteredCreditAccounts.Count == 0)
            {
                combinedCreditUtilization = null;
                utilizationErrorMessage = "No credit accounts are available for the selected provider.";
                return;
            }

            isLoadingUtilization = true;
            utilizationErrorMessage = null;
            try
            {
                var request = new ZInCombinedCreditUtilizationRequest(
                    FilteredCreditAccounts
                        .Select(account => new ZInCreditAccountReference(account.Provider, account.AccountNumber))
                        .ToList());
                combinedCreditUtilization = await ZakaInsightsClient.PostAsync<ZInCombinedCreditUtilizationRequest, ZInCreditUtilization>(
                    "api/financial-data/credit-utilization/combined",
                    request);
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

        private MonthlyCreditUtilizationPoint? LatestMonthlyUtilizationPoint => MonthlyUtilizationPoints.LastOrDefault();

        private decimal LatestVisibleUtilizationPercent => LatestMonthlyUtilizationPoint?.UtilizationPercent ?? 0m;

        private decimal LatestVisibleUtilizedAmount => LatestMonthlyUtilizationPoint?.UtilizedAmount ?? 0m;

        private decimal PeakVisibleUtilizationPercent => MonthlyUtilizationPoints.Count == 0
            ? 0m
            : MonthlyUtilizationPoints.Max(point => point.UtilizationPercent);

        private Task OnUtilizationPeriodChanged(CreditUtilizationPeriod value)
        {
            utilizationPeriod = value;
            if (value == CreditUtilizationPeriod.Custom)
            {
                utilizationFromDate ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
                utilizationToDate ??= DateTime.Today;
            }

            return Task.CompletedTask;
        }

        private Task OnUtilizationFromDateChanged(DateTime? value)
        {
            utilizationFromDate = value;
            utilizationPeriod = CreditUtilizationPeriod.Custom;
            return Task.CompletedTask;
        }

        private Task OnUtilizationToDateChanged(DateTime? value)
        {
            utilizationToDate = value;
            utilizationPeriod = CreditUtilizationPeriod.Custom;
            return Task.CompletedTask;
        }

        private DateTime? GetUtilizationPeriodStart()
        {
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            return utilizationPeriod switch
            {
                CreditUtilizationPeriod.ThreeMonths => currentMonth.AddMonths(-2),
                CreditUtilizationPeriod.SixMonths => currentMonth.AddMonths(-5),
                CreditUtilizationPeriod.TwelveMonths => currentMonth.AddMonths(-11),
                CreditUtilizationPeriod.Custom => utilizationFromDate?.Date,
                _ => null
            };
        }

        private DateTime? GetUtilizationPeriodEnd()
        {
            return utilizationPeriod == CreditUtilizationPeriod.Custom
                ? utilizationToDate?.Date
                : DateTime.Today;
        }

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

        private void OpenDeleteStatementDialog(DateTime statementMonth)
        {
            statementPendingDeletion = new DateTime(statementMonth.Year, statementMonth.Month, 1);
            actionErrorMessage = null;
            isDeleteStatementDialogOpen = true;
        }

        private void CloseDeleteStatementDialog()
        {
            isDeleteStatementDialogOpen = false;
            statementPendingDeletion = null;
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

        private async Task DeleteStatementAsync()
        {
            if (SelectedAccount == null || statementPendingDeletion == null || isDeletingStatement) return;

            isDeletingStatement = true;
            actionErrorMessage = null;
            try
            {
                var provider = Uri.EscapeDataString(SelectedAccount.Provider);
                var accountNumber = Uri.EscapeDataString(SelectedAccount.AccountNumber);
                var statementMonth = statementPendingDeletion.Value;

                await ZakaInsightsClient.DeleteAsync(
                    $"api/financial-data/providers/{provider}/accounts/{accountNumber}/statements/{statementMonth.Year}/{statementMonth.Month}");

                isDeleteStatementDialogOpen = false;
                statementPendingDeletion = null;
                await LoadAccountsAsync();
            }
            catch (Exception ex)
            {
                actionErrorMessage = ex.Message;
            }
            finally
            {
                isDeletingStatement = false;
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
            EnsureFilteredSelection();
        }

        private void EnsureFilteredSelection()
        {
            if (SelectedAccount != null && VisibleAccounts.Any(IsSelected)) return;
            var first = VisibleAccounts.FirstOrDefault();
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

        private static string FormatUploadedAt(DateTime value)
        {
            var displayValue = value.Kind == DateTimeKind.Utc
                ? value.ToLocalTime()
                : value;

            return displayValue.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private static ApexCharts.ApexChartOptions<MonthlyCreditUtilizationPoint> CreateUtilizationChartOptions(
            decimal creditLimit)
        {
            var options = new ApexCharts.ApexChartOptions<MonthlyCreditUtilizationPoint>
            {
                Chart = new ApexCharts.Chart
                {
                    Toolbar = new ApexCharts.Toolbar
                    {
                        Show = false
                    }
                },
                Tooltip = new ApexCharts.Tooltip
                {
                    Y = new ApexCharts.TooltipY
                    {
                        Formatter = """
                            function(value, options) {
                                if (value === null || value === undefined || isNaN(value)) {
                                    return value;
                                }

                                if (options && options.seriesIndex === 1) {
                                    return 'R' + Number(value).toLocaleString('en-ZA', {
                                        minimumFractionDigits: 2,
                                        maximumFractionDigits: 2
                                    });
                                }

                                const point = options.w.config.series[0].data[options.dataPointIndex];
                                const amount = point && point.itemsData && point.itemsData.UtilizedAmount !== undefined
                                    ? Number(point.itemsData.UtilizedAmount)
                                    : null;
                                const amountText = amount === null
                                    ? ''
                                    : ' / R' + amount.toLocaleString('en-ZA', {
                                        minimumFractionDigits: 2,
                                        maximumFractionDigits: 2
                                    });

                                return Number(value).toFixed(1) + '%' + amountText;
                            }
                            """
                    }
                },
                DataLabels = new ApexCharts.DataLabels
                {
                    Enabled = true,
                    Formatter = """
                        function(value, options) {
                            if (options && options.seriesIndex === 1) {
                                return 'R' + Number(value || 0).toLocaleString('en-ZA', {
                                    maximumFractionDigits: 0
                                });
                            }

                            return Number(value || 0).toFixed(1) + '%';
                        }
                        """
                },
                PlotOptions = new ApexCharts.PlotOptions
                {
                    Bar = new ApexCharts.PlotOptionsBar
                    {
                        BorderRadius = 4,
                        ColumnWidth = "46%"
                    }
                },
                Yaxis =
                [
                    new ApexCharts.YAxis
                    {
                        Min = 0,
                        Max = 100,
                        Title = new ApexCharts.AxisTitle
                        {
                            Text = "Utilization"
                        },
                        Labels = new ApexCharts.YAxisLabels
                        {
                            Formatter = """
                                function(value) {
                                    return Number(value || 0).toFixed(0) + '%';
                                }
                                """
                        }
                    },
                    new ApexCharts.YAxis
                    {
                        Opposite = true,
                        Min = 0,
                        Max = creditLimit > 0m ? creditLimit : null,
                        Title = new ApexCharts.AxisTitle
                        {
                            Text = "Balance used"
                        },
                        Labels = new ApexCharts.YAxisLabels
                        {
                            Formatter = """
                                function(value) {
                                    return 'R' + Number(value || 0).toLocaleString('en-ZA', {
                                        maximumFractionDigits: 0
                                    });
                                }
                                """
                        }
                    }
                ]
            };
            options.Xaxis = new ApexCharts.XAxis
            {
                Title = new ApexCharts.AxisTitle
                {
                    Text = "Statement month"
                },
                Labels = new ApexCharts.XAxisLabels
                {
                    Rotate = -45
                }
            };

            return options;
        }

        private sealed record MonthlyCreditUtilizationPoint(
            DateTime Month,
            decimal UtilizationPercent,
            decimal UtilizedAmount,
            decimal CreditLimit)
        {
            public string MonthLabel => Month.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }
    }
}
