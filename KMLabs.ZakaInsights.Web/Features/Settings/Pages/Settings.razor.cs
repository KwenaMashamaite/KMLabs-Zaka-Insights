using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Settings.Pages
{
    public partial class Settings : IDisposable
    {
        [Inject]
        private IThemePreferenceService ThemePreferenceService { get; set; } = default!;

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private bool isDarkMode;
        private bool internalTransferMatchingEnabled = true;
        private bool crossBankTransferMatchingEnabled = true;
        private string? errorMessage;
        private bool isLoadingFinancialSettings;
        private bool isDocumentPasswordSet;
        private bool isDocumentPasswordDialogOpen;
        private bool isLoadingDeliverySettings;
        private bool isSavingDeliverySettings;
        private bool usesDefaultDeliverySchedule = true;
        private int? deliveryDayOfMonth;
        private TimeSpan? deliveryTime;
        private int defaultDeliveryDay;
        private TimeSpan defaultDeliveryTime;
        private string deliveryTimeZoneId = string.Empty;
        private string? deliverySuccessMessage;
        private bool savedUsesDefaultDeliverySchedule = true;
        private int? savedDeliveryDayOfMonth;
        private TimeSpan? savedDeliveryTime;

        private bool HasDeliveryScheduleChanges =>
            usesDefaultDeliverySchedule != savedUsesDefaultDeliverySchedule ||
            (!usesDefaultDeliverySchedule &&
                (deliveryDayOfMonth != savedDeliveryDayOfMonth || deliveryTime != savedDeliveryTime));

        protected override void OnInitialized()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadFinancialSettingsAsync();
            await LoadDocumentPasswordStatusAsync();
            await LoadDeliverySettingsAsync();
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
            deliverySuccessMessage = null;
        }

        private void SetDeliveryDayOfMonth(int? value)
        {
            deliveryDayOfMonth = value;
            deliverySuccessMessage = null;
        }

        private void SetDeliveryTime(TimeSpan? value)
        {
            deliveryTime = value;
            deliverySuccessMessage = null;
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
                        : TimeOnly.FromTimeSpan(deliveryTime.Value));
                var settings = await ZakaInsightsClient.PutAsync<UpdateBudgetDocumentDeliverySettings, BudgetDocumentDeliverySettings>(
                    "api/settings/budget-document-delivery",
                    request);
                ApplyDeliverySettings(settings);
                deliverySuccessMessage = "Delivery schedule saved.";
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
            savedUsesDefaultDeliverySchedule = usesDefaultDeliverySchedule;
            savedDeliveryDayOfMonth = deliveryDayOfMonth;
            savedDeliveryTime = deliveryTime;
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
