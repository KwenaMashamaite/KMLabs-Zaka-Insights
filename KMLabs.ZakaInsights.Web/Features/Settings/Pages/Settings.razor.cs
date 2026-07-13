using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;

namespace KMLabs.ZakaInsights.Web.Features.Settings.Pages
{
    public partial class Settings : IDisposable
    {
        [Inject]
        private IThemePreferenceService ThemePreferenceService { get; set; } = default!;

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IClientFeatureService ClientFeatureService { get; set; } = default!;

        private bool isDarkMode;
        private bool internalTransferMatchingEnabled = true;
        private bool crossBankTransferMatchingEnabled = true;
        private string? errorMessage;
        private bool isLoadingFinancialSettings;
        private bool isDocumentPasswordSet;
        private bool isDocumentPasswordDialogOpen;
        private bool isLoadingDeliverySettings;
        private bool isSavingDeliverySettings;
        private bool isAdvancedReportsEnabled;
        private bool usesDefaultDeliverySchedule = true;
        private int? deliveryDayOfMonth;
        private TimeSpan? deliveryTime;
        private int defaultDeliveryDay;
        private TimeSpan defaultDeliveryTime;
        private string deliveryTimeZoneId = string.Empty;
        private string? deliverySuccessMessage;
        private string? deliveryWarningMessage;
        private BudgetDocumentDeliveryReportSelection deliveryReportSelection =
            BudgetDocumentDeliveryReportSelection.Standard;
        private bool savedUsesDefaultDeliverySchedule = true;
        private int? savedDeliveryDayOfMonth;
        private TimeSpan? savedDeliveryTime;
        private BudgetDocumentDeliveryReportSelection savedDeliveryReportSelection =
            BudgetDocumentDeliveryReportSelection.Standard;

        private bool HasDeliveryScheduleChanges =>
            usesDefaultDeliverySchedule != savedUsesDefaultDeliverySchedule ||
            deliveryReportSelection != savedDeliveryReportSelection ||
            (!usesDefaultDeliverySchedule &&
                (deliveryDayOfMonth != savedDeliveryDayOfMonth || deliveryTime != savedDeliveryTime));

        private bool HasUnavailableDeliveryReportSelection =>
            !isAdvancedReportsEnabled &&
            deliveryReportSelection != BudgetDocumentDeliveryReportSelection.Standard;

        private string DeliveryReportDescription => deliveryReportSelection switch
        {
            BudgetDocumentDeliveryReportSelection.Advanced =>
                "Includes the complete report with AI-generated insights, interpretations and recommendations.",
            BudgetDocumentDeliveryReportSelection.Both =>
                "Sends both the calculation-based Standard report and the insight-rich Advanced report.",
            _ => "Includes the calculation-based report without AI-generated analysis."
        };

        protected override void OnInitialized()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadFeatureStatesAsync();
            await LoadFinancialSettingsAsync();
            await LoadDocumentPasswordStatusAsync();
            await LoadDeliverySettingsAsync();
        }

        private async Task LoadFeatureStatesAsync()
        {
            try
            {
                isAdvancedReportsEnabled = await ClientFeatureService.IsEnabledAsync(
                    FeatureNames.AdvancedBudgetReports);
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private async Task LoadDeliverySettingsAsync()
        {
            try
            {
                isLoadingDeliverySettings = true;
                var settings = await ZakaInsightsClient.GetAsync<BudgetDocumentDeliverySettings>(
                    "api/settings/budget-document-delivery");
                ApplyDeliverySettings(settings);
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isLoadingDeliverySettings = false; }
        }

        private void SetUsesDefaultDeliverySchedule(bool value)
        {
            usesDefaultDeliverySchedule = value;
            ClearDeliveryMessages();
        }

        private void SetDeliveryDayOfMonth(int? value)
        {
            deliveryDayOfMonth = value;
            ClearDeliveryMessages();
        }

        private void SetDeliveryTime(TimeSpan? value)
        {
            deliveryTime = value;
            ClearDeliveryMessages();
        }

        private void SetDeliveryReportSelection(BudgetDocumentDeliveryReportSelection value)
        {
            deliveryReportSelection = value;
            ClearDeliveryMessages();
        }

        private void ClearDeliveryMessages()
        {
            deliverySuccessMessage = null;
            deliveryWarningMessage = null;
        }

        private async Task SaveDeliverySettingsAsync()
        {
            try
            {
                isSavingDeliverySettings = true;
                errorMessage = null;
                deliverySuccessMessage = null;
                var request = new UpdateBudgetDocumentDeliverySettings(
                    usesDefaultDeliverySchedule,
                    usesDefaultDeliverySchedule ? null : deliveryDayOfMonth,
                    usesDefaultDeliverySchedule || !deliveryTime.HasValue
                        ? null
                        : TimeOnly.FromTimeSpan(deliveryTime.Value),
                    deliveryReportSelection);
                var settings = await ZakaInsightsClient.PutAsync<UpdateBudgetDocumentDeliverySettings, BudgetDocumentDeliverySettings>(
                    "api/settings/budget-document-delivery",
                    request);
                ApplyDeliverySettings(settings);
                deliverySuccessMessage = "Delivery schedule saved.";
                deliveryWarningMessage = settings.CurrentReportWillBeResent
                    ? "This report was already sent. It will be sent again at the newly selected date and time."
                    : null;
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isSavingDeliverySettings = false; }
        }

        private void ApplyDeliverySettings(BudgetDocumentDeliverySettings settings)
        {
            usesDefaultDeliverySchedule = settings.UsesDefaultSchedule;
            deliveryDayOfMonth = settings.DayOfMonth;
            deliveryTime = settings.RunAt.ToTimeSpan();
            defaultDeliveryDay = settings.DefaultDayOfMonth;
            defaultDeliveryTime = settings.DefaultRunAt.ToTimeSpan();
            deliveryTimeZoneId = settings.TimeZoneId;
            deliveryReportSelection = settings.ReportSelection;
            savedUsesDefaultDeliverySchedule = usesDefaultDeliverySchedule;
            savedDeliveryDayOfMonth = deliveryDayOfMonth;
            savedDeliveryTime = deliveryTime;
            savedDeliveryReportSelection = deliveryReportSelection;
        }

        private async Task LoadDocumentPasswordStatusAsync()
        {
            try
            {
                var status = await ZakaInsightsClient.GetAsync<DocumentPasswordStatus>("api/settings/document-password");
                isDocumentPasswordSet = status.IsSet;
            }
            catch (Exception ex) { errorMessage = ex.Message; }
        }

        private void OpenDocumentPasswordDialog() => isDocumentPasswordDialogOpen = true;
        private void CloseDocumentPasswordDialog() => isDocumentPasswordDialogOpen = false;
        private void DocumentPasswordSaved()
        {
            isDocumentPasswordSet = true;
            isDocumentPasswordDialogOpen = false;
        }

        public void Dispose()
        {
            ThemePreferenceService.ThemeChanged -= OnThemeChanged;
        }

        private async Task SetDarkModeAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                await ThemePreferenceService.SetDarkModeAsync(enabled);
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private async Task LoadFinancialSettingsAsync()
        {
            try
            {
                isLoadingFinancialSettings = true;
                errorMessage = null;
                var settings = await ZakaInsightsClient
                    .GetAsync<FinancialSettings>("api/settings/financial");
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isLoadingFinancialSettings = false;
            }
        }

        private async Task SetInternalTransferMatchingAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<FinancialSettings, FinancialSettings>(
                    "api/settings/financial",
                    new FinancialSettings(enabled, crossBankTransferMatchingEnabled));
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private async Task SetCrossBankTransferMatchingAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<FinancialSettings, FinancialSettings>(
                    "api/settings/financial",
                    new FinancialSettings(internalTransferMatchingEnabled, enabled));
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private void OnThemeChanged()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
