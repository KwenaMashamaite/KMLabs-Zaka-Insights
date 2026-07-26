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
        private bool isLoadingReminderSettings;
        private bool isSavingReminderSettings;
        private bool isLoadingNotificationSettings;
        private bool isSavingNotificationSettings;
        private bool paySlipRemindersEnabled;
        private bool budgetPeriodUpdatesEnabled = true;
        private bool budgetFinalizationUpdatesEnabled = true;
        private bool generatedReportEmailsEnabled = true;
        private bool savedNotificationPaySlipRemindersEnabled;
        private bool savedBudgetPeriodUpdatesEnabled = true;
        private bool savedBudgetFinalizationUpdatesEnabled = true;
        private bool savedGeneratedReportEmailsEnabled = true;
        private string? notificationSuccessMessage;
        private int? reminderDayOfMonth;
        private TimeSpan? reminderTime;
        private int? reminderFrequencyDays;
        private int? reminderMaxTimes;
        private string? reminderSuccessMessage;
        private bool savedPaySlipRemindersEnabled;
        private int? savedReminderDayOfMonth;
        private TimeSpan? savedReminderTime;
        private int? savedReminderFrequencyDays;
        private int? savedReminderMaxTimes;
        private BudgetDocumentDeliveryReportSelection deliveryReportSelection =
            BudgetDocumentDeliveryReportSelection.Standard;
        private bool savedUsesDefaultDeliverySchedule = true;
        private int? savedDeliveryDayOfMonth;
        private TimeSpan? savedDeliveryTime;
        private BudgetDocumentDeliveryReportSelection savedDeliveryReportSelection =
            BudgetDocumentDeliveryReportSelection.Standard;
        private SettingsSection activeSettingsSection = SettingsSection.Appearance;
        private NotificationSettingsSection activeNotificationSection = NotificationSettingsSection.EmailPreferences;

        private enum SettingsSection
        {
            Appearance,
            Notifications,
            FinancialData,
            DocumentSecurity
        }

        private enum NotificationSettingsSection
        {
            EmailPreferences,
            Reminders,
            ReportDelivery
        }

        private void SelectSettingsSection(SettingsSection section) => activeSettingsSection = section;

        private string GetSettingsNavigationClass(SettingsSection section) =>
            activeSettingsSection == section ? "settings-navigation-item active" : "settings-navigation-item";

        private void SelectNotificationSection(NotificationSettingsSection section) =>
            activeNotificationSection = section;

        private string GetNotificationNavigationClass(NotificationSettingsSection section) =>
            activeNotificationSection == section ? "settings-subnavigation-item active" : "settings-subnavigation-item";

        private bool HasDeliveryScheduleChanges =>
            usesDefaultDeliverySchedule != savedUsesDefaultDeliverySchedule ||
            deliveryReportSelection != savedDeliveryReportSelection ||
            (!usesDefaultDeliverySchedule &&
                (deliveryDayOfMonth != savedDeliveryDayOfMonth || deliveryTime != savedDeliveryTime));

        private bool HasUnavailableDeliveryReportSelection =>
            !isAdvancedReportsEnabled &&
            deliveryReportSelection != BudgetDocumentDeliveryReportSelection.Standard;

        private bool HasReminderSettingsChanges =>
            paySlipRemindersEnabled != savedPaySlipRemindersEnabled ||
            (paySlipRemindersEnabled &&
                (reminderDayOfMonth != savedReminderDayOfMonth ||
                    reminderTime != savedReminderTime ||
                    reminderFrequencyDays != savedReminderFrequencyDays ||
                    reminderMaxTimes != savedReminderMaxTimes));

        private bool HasNotificationSettingsChanges =>
            paySlipRemindersEnabled != savedNotificationPaySlipRemindersEnabled ||
            budgetPeriodUpdatesEnabled != savedBudgetPeriodUpdatesEnabled ||
            budgetFinalizationUpdatesEnabled != savedBudgetFinalizationUpdatesEnabled ||
            generatedReportEmailsEnabled != savedGeneratedReportEmailsEnabled;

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
            await LoadNotificationSettingsAsync();
            await LoadReminderSettingsAsync();
        }

        private async Task LoadNotificationSettingsAsync()
        {
            try
            {
                isLoadingNotificationSettings = true;
                var settings = await ZakaInsightsClient.GetAsync<NotificationSettings>(
                    "api/settings/notifications");
                ApplyNotificationSettings(settings);
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isLoadingNotificationSettings = false; }
        }

        private void SetNotificationPaySlipRemindersEnabled(bool value)
        {
            paySlipRemindersEnabled = value;
            notificationSuccessMessage = null;
            reminderSuccessMessage = null;
        }

        private void SetBudgetPeriodUpdatesEnabled(bool value)
        {
            budgetPeriodUpdatesEnabled = value;
            notificationSuccessMessage = null;
        }

        private void SetBudgetFinalizationUpdatesEnabled(bool value)
        {
            budgetFinalizationUpdatesEnabled = value;
            notificationSuccessMessage = null;
        }

        private void SetGeneratedReportEmailsEnabled(bool value)
        {
            generatedReportEmailsEnabled = value;
            notificationSuccessMessage = null;
        }

        private async Task SaveNotificationSettingsAsync()
        {
            try
            {
                isSavingNotificationSettings = true;
                errorMessage = null;
                notificationSuccessMessage = null;
                var request = new UpdateNotificationSettingsRequest(
                    paySlipRemindersEnabled,
                    budgetPeriodUpdatesEnabled,
                    budgetFinalizationUpdatesEnabled,
                    generatedReportEmailsEnabled);
                var settings = await ZakaInsightsClient
                    .PutAsync<UpdateNotificationSettingsRequest, NotificationSettings>(
                        "api/settings/notifications",
                        request);
                ApplyNotificationSettings(settings);
                savedPaySlipRemindersEnabled = settings.PaySlipUploadRemindersEnabled;
                notificationSuccessMessage = "Email preferences saved.";
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isSavingNotificationSettings = false; }
        }

        private void ApplyNotificationSettings(NotificationSettings settings)
        {
            paySlipRemindersEnabled = settings.PaySlipUploadRemindersEnabled;
            budgetPeriodUpdatesEnabled = settings.BudgetPeriodUpdatesEnabled;
            budgetFinalizationUpdatesEnabled = settings.BudgetFinalizationUpdatesEnabled;
            generatedReportEmailsEnabled = settings.GeneratedReportEmailsEnabled;
            savedNotificationPaySlipRemindersEnabled = paySlipRemindersEnabled;
            savedBudgetPeriodUpdatesEnabled = budgetPeriodUpdatesEnabled;
            savedBudgetFinalizationUpdatesEnabled = budgetFinalizationUpdatesEnabled;
            savedGeneratedReportEmailsEnabled = generatedReportEmailsEnabled;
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

        private async Task LoadReminderSettingsAsync()
        {
            try
            {
                isLoadingReminderSettings = true;
                var settings = await ZakaInsightsClient.GetAsync<PaySlipUploadReminderSettings>(
                    "api/settings/payslip-upload-reminders");
                ApplyReminderSettings(settings);
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isLoadingReminderSettings = false; }
        }

        private void SetPaySlipRemindersEnabled(bool value)
        {
            paySlipRemindersEnabled = value;
            notificationSuccessMessage = null;
            ClearReminderMessages();
        }

        private void SetReminderDayOfMonth(int? value)
        {
            reminderDayOfMonth = value;
            ClearReminderMessages();
        }

        private void SetReminderTime(TimeSpan? value)
        {
            reminderTime = value;
            ClearReminderMessages();
        }

        private void SetReminderFrequencyDays(int? value)
        {
            reminderFrequencyDays = value;
            ClearReminderMessages();
        }

        private void SetReminderMaxTimes(int? value)
        {
            reminderMaxTimes = value;
            ClearReminderMessages();
        }

        private void ClearReminderMessages()
        {
            reminderSuccessMessage = null;
        }

        private async Task SaveReminderSettingsAsync()
        {
            try
            {
                isSavingReminderSettings = true;
                errorMessage = null;
                reminderSuccessMessage = null;
                var request = new UpdatePaySlipUploadReminderSettings(
                    paySlipRemindersEnabled,
                    paySlipRemindersEnabled ? reminderDayOfMonth : null,
                    paySlipRemindersEnabled && reminderTime.HasValue
                        ? TimeOnly.FromTimeSpan(reminderTime.Value)
                        : null,
                    paySlipRemindersEnabled ? reminderFrequencyDays : null,
                    paySlipRemindersEnabled ? reminderMaxTimes : null);
                var settings = await ZakaInsightsClient.PutAsync<UpdatePaySlipUploadReminderSettings, PaySlipUploadReminderSettings>(
                    "api/settings/payslip-upload-reminders",
                    request);
                ApplyReminderSettings(settings);
                reminderSuccessMessage = settings.Enabled
                    ? "Reminder settings saved."
                    : "Payslip reminders disabled.";
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isSavingReminderSettings = false; }
        }

        private void ApplyReminderSettings(PaySlipUploadReminderSettings settings)
        {
            paySlipRemindersEnabled = settings.Enabled;
            reminderDayOfMonth = settings.DayOfMonth;
            reminderTime = settings.RunAt.ToTimeSpan();
            reminderFrequencyDays = settings.FrequencyDays;
            reminderMaxTimes = settings.MaxTimes;
            savedPaySlipRemindersEnabled = paySlipRemindersEnabled;
            savedNotificationPaySlipRemindersEnabled = paySlipRemindersEnabled;
            savedReminderDayOfMonth = reminderDayOfMonth;
            savedReminderTime = reminderTime;
            savedReminderFrequencyDays = reminderFrequencyDays;
            savedReminderMaxTimes = reminderMaxTimes;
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
