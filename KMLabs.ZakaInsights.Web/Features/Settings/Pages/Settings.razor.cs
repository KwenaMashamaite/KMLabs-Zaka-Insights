using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.JSInterop;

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

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        private bool isDarkMode;
        private bool internalTransferMatchingEnabled = true;
        private bool crossBankTransferMatchingEnabled = true;
        private bool unprocessedTransactionsEnabled = true;
        private SpendingAnalysisPeriod spendingAnalysisPeriod = SpendingAnalysisPeriod.PreviousMonth;
        private SavingsContributionPeriod savingsContributionPeriod = SavingsContributionPeriod.PreviousMonth;
        private bool includeBudgets = true;
        private bool includeIncomeBreakdown = true;
        private bool includeTransactionsBreakdown = true;
        private bool includeSavingsBreakdown = true;
        private bool includeBenefits = true;
        private bool includeAiInsights;
        private bool interimBudgetReportsEnabled;
        private string? errorMessage;
        private bool isLoadingFinancialSettings;
        private bool isSavingFinancialSettings;
        private bool isDocumentPasswordSet;
        private bool isDocumentPasswordDialogOpen;
        private bool isLoadingDeliverySettings;
        private bool isSavingDeliverySettings;
        private bool isAiInsightsEnabled;
        private bool isPersistentChatHistoryEnabled;
        private bool isFinancialAdvisorEnabled;
        private bool isExternalResearchEnabled;
        private bool isLoadingAiSettings;
        private bool isSavingAiSettings;
        private ChatHistoryRetentionPeriod chatHistoryRetentionPeriod = ChatHistoryRetentionPeriod.Never;
        private string? aiSettingsSuccessMessage;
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
        private bool savedUsesDefaultDeliverySchedule = true;
        private int? savedDeliveryDayOfMonth;
        private TimeSpan? savedDeliveryTime;
        private SettingsSection activeSettingsSection = SettingsSection.Appearance;
        private NotificationSettingsSection activeNotificationSection = NotificationSettingsSection.EmailPreferences;
        private FinancialDataSection activeFinancialSection = FinancialDataSection.Transactions;
        private AiSettingsSection activeAiSection = AiSettingsSection.Features;
        private string settingsSearch = string.Empty;
        private List<PersonalAccessToken> personalAccessTokens = [];
        private bool isLoadingPersonalAccessTokens;
        private bool isSavingPersonalAccessToken;
        private bool isCreateTokenDialogOpen;
        private string newTokenName = string.Empty;
        private bool newTokenCanRead = true;
        private bool newTokenCanWrite;
        private bool newTokenCanReadProposal = true;
        private bool newTokenCanReadItems = true;
        private bool newTokenCanWriteItems;
        private bool newTokenCanReadItemTransactions = true;
        private int? newTokenExpiryDays = 365;
        private IssuedPersonalAccessToken? issuedPersonalAccessToken;
        private PersonalAccessToken? tokenPendingAction;
        private TokenDialogMode tokenDialogMode;
        private string? copyTokenMessage;

        private static readonly (int? Days, string Label)[] ExpiryOptions =
            [(30, "30 days"), (90, "90 days"), (365, "1 year"), (null, "Never")];

        private static readonly IReadOnlyList<SettingSearchItem> SearchableSettings =
        [
            new(
                "Dark mode",
                "Appearance",
                "Use a darker interface across the app.",
                "Theme appearance darker interface colours",
                SettingsSection.Appearance),
            new(
                "Email preferences",
                "Notifications · Email preferences",
                "Choose which optional updates are sent to your registered email address.",
                "Optional email notifications communication types",
                SettingsSection.Notifications,
                NotificationSettingsSection.EmailPreferences),
            new(
                "Payslip and budget setup reminders",
                "Notifications · Email preferences",
                "Control emails about missing payslips and budget setup.",
                "Payslip upload missing budget setup reminder email",
                SettingsSection.Notifications,
                NotificationSettingsSection.EmailPreferences),
            new(
                "Budget period updates",
                "Notifications · Email preferences",
                "Receive an email when a new budget period is ready.",
                "New budget period ready email notification",
                SettingsSection.Notifications,
                NotificationSettingsSection.EmailPreferences),
            new(
                "Budget finalization updates",
                "Notifications · Email preferences",
                "Receive confirmation when a budget is finalized.",
                "Finalized budget confirmation email notification",
                SettingsSection.Notifications,
                NotificationSettingsSection.EmailPreferences),
            new(
                "Generated budget reports",
                "Notifications · Email preferences",
                "Control automatic report emails for completed and finalized budget periods.",
                "Automatic completed finalized report email",
                SettingsSection.Notifications,
                NotificationSettingsSection.EmailPreferences),
            new(
                "Payslip reminder schedule",
                "Notifications · Payslip reminders",
                "Set the reminder date, time, frequency and maximum number of reminders.",
                "Reminder date time repeat frequency maximum",
                SettingsSection.Notifications,
                NotificationSettingsSection.Reminders),
            new(
                "Budget report delivery",
                "Notifications · Report delivery",
                "Choose the automated report schedule.",
                "Automated report schedule day time",
                SettingsSection.Notifications,
                NotificationSettingsSection.ReportDelivery),
            new(
                "AI insights",
                "Financial data · Budget reports",
                "Include tailored interpretations, key insights and recommendations in generated reports.",
                "AI report content interpretations recommendations",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Financial advisor",
                "AI · Financial advisor",
                "Enable personalised AI guidance grounded in your financial data.",
                "AI financial advisor guidance recommendations professional advice",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.Features),
            new(
                "When Financial Chat opens",
                "AI · Chat opening",
                "Start a new chat or reopen the last saved conversation.",
                "new chat last chat startup reopen saved conversation",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.Features),
            new(
                "After voice input",
                "AI · Voice input",
                "Choose whether to review or automatically send a Financial Chat dictation.",
                "voice microphone dictation review automatically send",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.Features),
            new(
                "Chat context",
                "AI · Chat context",
                "Choose the model-facing history strategy without changing saved conversations.",
                "financial chat context sliding window recent messages",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.Features),
            new(
                "Chat history",
                "AI · Chat history",
                "Choose how long completed AI conversations remain available.",
                "AI assistant conversation permanent storage retention delete duration",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.ChatHistory),
            new(
                "External research",
                "AI · AI features",
                "Look up current public information for financial comparisons.",
                "AI external research web search market industry benchmark public sources",
                SettingsSection.Ai,
                AiSection: AiSettingsSection.Features),
            new(
                "Inter-account transfer matching",
                "Financial data · Transactions",
                "Match transfers between your own accounts and exclude cancel-out pairs from totals.",
                "Internal transfers matching insights totals unallocated budgets",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.Transactions),
            new(
                "Cross-bank transfer matching",
                "Financial data · Transactions",
                "Match transfers between your banks and exclude cancel-out pairs from totals.",
                "Transfers between banks matching insights totals",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.Transactions),
            new(
                "Unprocessed transactions",
                "Financial data · Transactions",
                "Choose whether transactions without money-in, money-out or fee values are displayed.",
                "Unprocessed transactions display empty money fields no amount money in money out fees",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.Transactions),
            new(
                "Budget report generation",
                "Financial data · Budget reports",
                "Choose which sections, spending comparisons and savings trends appear in generated budget reports.",
                "Budget report generation sections spending analysis savings account health comparison period previous months",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Savings account health",
                "Financial data · Budget reports",
                "Choose how many previous months of savings balance history appear in generated reports.",
                "Savings account health balance trend report previous month three six months",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Budget report sections",
                "Financial data · Budget reports",
                "Choose which optional sections appear in generated budget reports.",
                "Budget reports sections budgets salary transactions breakdown",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Income breakdown",
                "Financial data · Budget reports",
                "Include income sources and salary details in generated budget reports.",
                "Income salary payslip earnings deductions cost to company",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Transactions breakdown",
                "Financial data · Budget reports",
                "Include transaction details in generated budget reports.",
                "Transactions appendix budget category details",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Savings breakdown",
                "Financial data · Budget reports",
                "Include savings account health and goal progress in generated budget reports.",
                "Savings account health savings progress goals breakdown",
                SettingsSection.FinancialData,
                null,
                FinancialDataSection.BudgetReports),
            new(
                "Personal access tokens",
                "API access",
                "Create credentials for external applications to access budgets.",
                "API PAT integrations budgets read write token expiry",
                SettingsSection.ApiAccess),
            new(
                "Document password",
                "Document security",
                "Manage password protection for generated documents and uploaded files.",
                "PDF password protection generated documents uploaded files reset",
                SettingsSection.DocumentSecurity)
        ];

        private enum SettingsSection
        {
            Appearance,
            Notifications,
            FinancialData,
            Ai,
            ApiAccess,
            DocumentSecurity
        }

        private enum NotificationSettingsSection
        {
            EmailPreferences,
            Reminders,
            ReportDelivery
        }

        private enum FinancialDataSection
        {
            Transactions,
            BudgetReports
        }

        private enum AiSettingsSection
        {
            Features,
            ChatHistory
        }

        private sealed record SettingSearchItem(
            string Label,
            string Location,
            string Description,
            string SearchTerms,
            SettingsSection Section,
            NotificationSettingsSection? NotificationSection = null,
            FinancialDataSection? FinancialSection = null,
            AiSettingsSection? AiSection = null);

        private bool HasSettingsSearch => !string.IsNullOrWhiteSpace(settingsSearch);

        private string SettingsSearchSummary =>
            SettingsSearchResults.Count == 1
                ? $"1 setting matches “{settingsSearch.Trim()}”."
                : $"{SettingsSearchResults.Count} settings match “{settingsSearch.Trim()}”.";

        private IReadOnlyList<SettingSearchItem> SettingsSearchResults
        {
            get
            {
                var terms = settingsSearch.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (terms.Length == 0)
                {
                    return [];
                }

                return SearchableSettings
                    .Where(item => item.AiSection != AiSettingsSection.ChatHistory || isPersistentChatHistoryEnabled)
                    .Where(item => terms.All(term =>
                        item.Label.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        item.Location.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        item.SearchTerms.Contains(term, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }
        }

        private void OnSettingsSearchChanged(ChangeEventArgs args)
        {
            settingsSearch = args.Value?.ToString() ?? string.Empty;
        }

        private void SelectSearchResult(SettingSearchItem result)
        {
            activeSettingsSection = result.Section;
            if (result.NotificationSection.HasValue)
            {
                activeNotificationSection = result.NotificationSection.Value;
            }

            if (result.FinancialSection.HasValue)
            {
                activeFinancialSection = result.FinancialSection.Value;
            }

            if (result.AiSection.HasValue)
            {
                activeAiSection = result.AiSection.Value;
            }

            settingsSearch = string.Empty;
        }

        private void SelectSettingsSection(SettingsSection section) => activeSettingsSection = section;

        private string GetSettingsNavigationClass(SettingsSection section) =>
            activeSettingsSection == section ? "settings-navigation-item active" : "settings-navigation-item";

        private void SelectNotificationSection(NotificationSettingsSection section) =>
            activeNotificationSection = section;

        private string GetNotificationNavigationClass(NotificationSettingsSection section) =>
            activeNotificationSection == section ? "settings-subnavigation-item active" : "settings-subnavigation-item";

        private void SelectFinancialSection(FinancialDataSection section) =>
            activeFinancialSection = section;

        private string GetFinancialNavigationClass(FinancialDataSection section) =>
            activeFinancialSection == section ? "settings-subnavigation-item active" : "settings-subnavigation-item";

        private void SelectAiSection(AiSettingsSection section) => activeAiSection = section;

        private string GetAiNavigationClass(AiSettingsSection section) =>
            activeAiSection == section ? "settings-subnavigation-item active" : "settings-subnavigation-item";

        private bool HasDeliveryScheduleChanges =>
            usesDefaultDeliverySchedule != savedUsesDefaultDeliverySchedule ||
            (!usesDefaultDeliverySchedule &&
                (deliveryDayOfMonth != savedDeliveryDayOfMonth || deliveryTime != savedDeliveryTime));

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

        protected override void OnInitialized()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadFeatureStatesAsync();
            await LoadAiSettingsAsync();
            await LoadFinancialSettingsAsync();
            await LoadDocumentPasswordStatusAsync();
            await LoadDeliverySettingsAsync();
            await LoadNotificationSettingsAsync();
            await LoadReminderSettingsAsync();
            await LoadPersonalAccessTokensAsync();
        }

        private async Task LoadAiSettingsAsync()
        {
            try
            {
                isLoadingAiSettings = true;
                var settings = await ZakaInsightsClient.GetAsync<AiSettings>("api/settings/ai");
                isPersistentChatHistoryEnabled = settings.PersistentChatHistoryEnabled;
                chatHistoryRetentionPeriod = settings.ChatHistoryRetentionPeriod;
                isFinancialAdvisorEnabled = settings.FinancialAdvisorEnabled;
                isExternalResearchEnabled = settings.ExternalResearchEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isLoadingAiSettings = false;
            }
        }

        private async Task SetChatHistoryRetentionPeriodAsync(ChatHistoryRetentionPeriod retentionPeriod)
        {
            try
            {
                isSavingAiSettings = true;
                errorMessage = null;
                aiSettingsSuccessMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<UpdateAiSettingsRequest, AiSettings>(
                    "api/settings/ai",
                    new UpdateAiSettingsRequest(
                        retentionPeriod,
                        isFinancialAdvisorEnabled,
                        isExternalResearchEnabled));
                isPersistentChatHistoryEnabled = settings.PersistentChatHistoryEnabled;
                chatHistoryRetentionPeriod = settings.ChatHistoryRetentionPeriod;
                isFinancialAdvisorEnabled = settings.FinancialAdvisorEnabled;
                isExternalResearchEnabled = settings.ExternalResearchEnabled;
                aiSettingsSuccessMessage = "Chat history duration saved.";
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingAiSettings = false;
            }
        }

        private async Task SetFinancialAdvisorEnabledAsync(bool enabled)
        {
            try
            {
                isSavingAiSettings = true;
                errorMessage = null;
                aiSettingsSuccessMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<UpdateAiSettingsRequest, AiSettings>(
                    "api/settings/ai",
                    new UpdateAiSettingsRequest(
                        chatHistoryRetentionPeriod,
                        enabled,
                        isExternalResearchEnabled));
                isPersistentChatHistoryEnabled = settings.PersistentChatHistoryEnabled;
                chatHistoryRetentionPeriod = settings.ChatHistoryRetentionPeriod;
                isFinancialAdvisorEnabled = settings.FinancialAdvisorEnabled;
                isExternalResearchEnabled = settings.ExternalResearchEnabled;
                aiSettingsSuccessMessage = enabled
                    ? "Financial advisor enabled."
                    : "Financial advisor disabled.";
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingAiSettings = false;
            }
        }

        private async Task SetExternalResearchEnabledAsync(bool enabled)
        {
            try
            {
                isSavingAiSettings = true;
                errorMessage = null;
                aiSettingsSuccessMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<UpdateAiSettingsRequest, AiSettings>(
                    "api/settings/ai",
                    new UpdateAiSettingsRequest(
                        chatHistoryRetentionPeriod,
                        isFinancialAdvisorEnabled,
                        enabled));
                isPersistentChatHistoryEnabled = settings.PersistentChatHistoryEnabled;
                chatHistoryRetentionPeriod = settings.ChatHistoryRetentionPeriod;
                isFinancialAdvisorEnabled = settings.FinancialAdvisorEnabled;
                isExternalResearchEnabled = settings.ExternalResearchEnabled;
                aiSettingsSuccessMessage = enabled
                    ? "External research enabled."
                    : "External research disabled.";
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingAiSettings = false;
            }
        }

        private bool CanCreateToken => !string.IsNullOrWhiteSpace(newTokenName) &&
            newTokenName.Trim().Length >= 2 &&
            (newTokenCanRead || newTokenCanWrite || newTokenCanReadProposal ||
             newTokenCanReadItems || newTokenCanWriteItems || newTokenCanReadItemTransactions);

        private async Task LoadPersonalAccessTokensAsync()
        {
            try
            {
                isLoadingPersonalAccessTokens = true;
                personalAccessTokens = (await ZakaInsightsClient.GetAsync<IReadOnlyList<PersonalAccessToken>>(
                    "api/personal-access-tokens")).ToList();
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isLoadingPersonalAccessTokens = false; }
        }

        private void OpenCreateTokenDialog()
        {
            newTokenName = string.Empty;
            newTokenCanRead = true;
            newTokenCanWrite = false;
            newTokenCanReadProposal = true;
            newTokenCanReadItems = true;
            newTokenCanWriteItems = false;
            newTokenCanReadItemTransactions = true;
            newTokenExpiryDays = 365;
            isCreateTokenDialogOpen = true;
            issuedPersonalAccessToken = null;
            tokenPendingAction = null;
        }

        private async Task CreateTokenAsync()
        {
            try
            {
                isSavingPersonalAccessToken = true;
                errorMessage = null;
                var expiresAt = newTokenExpiryDays.HasValue
                    ? DateTime.UtcNow.AddDays(newTokenExpiryDays.Value)
                    : (DateTime?)null;
                issuedPersonalAccessToken = await ZakaInsightsClient.PostAsync<CreatePersonalAccessTokenRequest, IssuedPersonalAccessToken>(
                    "api/personal-access-tokens",
                    new CreatePersonalAccessTokenRequest(
                        newTokenName, newTokenCanRead, newTokenCanWrite,
                        newTokenCanReadProposal, newTokenCanReadItems, newTokenCanWriteItems,
                        newTokenCanReadItemTransactions, expiresAt));
                isCreateTokenDialogOpen = false;
                await LoadPersonalAccessTokensAsync();
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isSavingPersonalAccessToken = false; }
        }

        private void OpenTokenDetails(PersonalAccessToken token)
        {
            tokenPendingAction = token;
            tokenDialogMode = TokenDialogMode.Details;
        }

        private void OpenRotateTokenDialog(PersonalAccessToken token)
        {
            tokenPendingAction = token;
            tokenDialogMode = TokenDialogMode.Rotate;
        }

        private void OpenDeleteTokenDialog(PersonalAccessToken token)
        {
            tokenPendingAction = token;
            tokenDialogMode = TokenDialogMode.Delete;
        }

        private async Task ConfirmTokenActionAsync()
        {
            if (tokenPendingAction is null) return;
            try
            {
                isSavingPersonalAccessToken = true;
                errorMessage = null;
                if (tokenDialogMode == TokenDialogMode.Rotate)
                {
                    issuedPersonalAccessToken = await ZakaInsightsClient.PostAsync<object, IssuedPersonalAccessToken>(
                        $"api/personal-access-tokens/{tokenPendingAction.Id}/revoke", new { });
                }
                else
                {
                    await ZakaInsightsClient.DeleteAsync($"api/personal-access-tokens/{tokenPendingAction.Id}");
                }
                tokenPendingAction = null;
                await LoadPersonalAccessTokensAsync();
            }
            catch (Exception ex) { errorMessage = ex.Message; }
            finally { isSavingPersonalAccessToken = false; }
        }

        private async Task CopyIssuedTokenAsync()
        {
            if (issuedPersonalAccessToken is null) return;
            await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", issuedPersonalAccessToken.Secret);
            copyTokenMessage = "Token copied.";
        }

        private void CloseTokenDialogs()
        {
            isCreateTokenDialogOpen = false;
            issuedPersonalAccessToken = null;
            tokenPendingAction = null;
            copyTokenMessage = null;
        }

        private static int PermissionCount(PersonalAccessToken token) =>
            (token.CanReadBudgets ? 1 : 0) + (token.CanWriteBudgets ? 1 : 0) +
            (token.CanReadBudgetProposal ? 1 : 0) + (token.CanReadBudgetItems ? 1 : 0) +
            (token.CanWriteBudgetItems ? 1 : 0) + (token.CanReadBudgetItemTransactions ? 1 : 0);
        private static string PermissionLabel(PersonalAccessToken token) =>
            PermissionCount(token) == 1 ? "1 budget permission" : $"{PermissionCount(token)} budget permissions";
        private static IReadOnlyList<string> PermissionDetails(PersonalAccessToken token)
        {
            var permissions = new List<string>();
            if (token.CanReadBudgets) permissions.Add("Budgets: Read");
            if (token.CanWriteBudgets) permissions.Add("Budgets: Write");
            if (token.CanReadBudgetProposal) permissions.Add("Budget proposal: Read");
            if (token.CanReadBudgetItems) permissions.Add("Budget items: Read");
            if (token.CanWriteBudgetItems) permissions.Add("Budget items: Write");
            if (token.CanReadBudgetItemTransactions) permissions.Add("Budget item transactions: Read");
            return permissions;
        }
        private static string FormatDate(DateTime value) => value.ToLocalTime().ToString("dd MMM yyyy");
        private static string FormatDateTime(DateTime value) => value.ToLocalTime().ToString("dd MMM yyyy, HH:mm");
        private static string FormatLastUsed(DateTime? value) => value.HasValue ? FormatDateTime(value.Value) : "Never";
        private static string FormatExpiry(DateTime? value) => value.HasValue ? FormatDate(value.Value) : "Never";
        private static string StatusLabel(PersonalAccessToken token) => token.RevokedAt.HasValue
            ? "Revoked"
            : token.ExpiresAt.HasValue && token.ExpiresAt <= DateTime.UtcNow ? "Expired" : "Active";
        private static string StatusClass(PersonalAccessToken token) =>
            $"api-status {StatusLabel(token).ToLowerInvariant()}";

        private enum TokenDialogMode { None, Details, Rotate, Delete }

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
                isAiInsightsEnabled = await ClientFeatureService.IsEnabledAsync(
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
                        : TimeOnly.FromTimeSpan(deliveryTime.Value));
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
            savedUsesDefaultDeliverySchedule = usesDefaultDeliverySchedule;
            savedDeliveryDayOfMonth = deliveryDayOfMonth;
            savedDeliveryTime = deliveryTime;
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
                unprocessedTransactionsEnabled = settings.UnprocessedTransactionsEnabled;
                spendingAnalysisPeriod = settings.SpendingAnalysisPeriod;
                savingsContributionPeriod = settings.SavingsContributionPeriod;
                includeBudgets = settings.ReportContent.IncludeBudgets;
                includeIncomeBreakdown = settings.ReportContent.IncludeIncomeBreakdown;
                includeTransactionsBreakdown = settings.ReportContent.IncludeTransactionsBreakdown;
                includeSavingsBreakdown = settings.ReportContent.IncludeSavingsBreakdown;
                includeBenefits = settings.ReportContent.IncludeBenefits;
                includeAiInsights = settings.ReportContent.IncludeAiInsights;
                interimBudgetReportsEnabled = settings.InterimBudgetReportsEnabled;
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
            await SaveFinancialSettingsAsync(
                enabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetCrossBankTransferMatchingAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                enabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetUnprocessedTransactionsAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                enabled);
        }

        private async Task SetSpendingAnalysisPeriodAsync(SpendingAnalysisPeriod period)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                period,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetSavingsContributionPeriodAsync(SavingsContributionPeriod period)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                period,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetIncomeBreakdownAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                enabled,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetTransactionsBreakdownAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                enabled,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetSavingsBreakdownAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                enabled,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetBenefitsAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                enabled,
                includeAiInsights,
                unprocessedTransactionsEnabled);
        }

        private async Task SetAiInsightsAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                enabled,
                unprocessedTransactionsEnabled);
        }

        private async Task SetInterimBudgetReportsAsync(bool enabled)
        {
            await SaveFinancialSettingsAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                spendingAnalysisPeriod,
                savingsContributionPeriod,
                includeBudgets,
                includeIncomeBreakdown,
                includeTransactionsBreakdown,
                includeSavingsBreakdown,
                includeBenefits,
                includeAiInsights,
                unprocessedTransactionsEnabled,
                enabled);
        }

        private async Task SaveFinancialSettingsAsync(
            bool internalTransferMatching,
            bool crossBankTransferMatching,
            SpendingAnalysisPeriod period,
            SavingsContributionPeriod contributionPeriod,
            bool reportBudgets,
            bool reportIncomeBreakdown,
            bool reportTransactionsBreakdown,
            bool reportSavingsBreakdown,
            bool reportBenefits,
            bool reportAiInsights,
            bool unprocessedTransactions,
            bool? interimReportsEnabled = null)
        {
            try
            {
                isSavingFinancialSettings = true;
                errorMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<FinancialSettings, FinancialSettings>(
                    "api/settings/financial",
                    new FinancialSettings(
                        internalTransferMatching,
                        crossBankTransferMatching,
                        period,
                        new BudgetReportContentSettings(
                            reportBudgets,
                            reportIncomeBreakdown,
                            reportTransactionsBreakdown,
                            reportSavingsBreakdown,
                            reportAiInsights,
                            reportBenefits),
                        contributionPeriod,
                        unprocessedTransactions,
                        interimReportsEnabled ?? interimBudgetReportsEnabled));
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
                unprocessedTransactionsEnabled = settings.UnprocessedTransactionsEnabled;
                spendingAnalysisPeriod = settings.SpendingAnalysisPeriod;
                savingsContributionPeriod = settings.SavingsContributionPeriod;
                includeBudgets = settings.ReportContent.IncludeBudgets;
                includeIncomeBreakdown = settings.ReportContent.IncludeIncomeBreakdown;
                includeTransactionsBreakdown = settings.ReportContent.IncludeTransactionsBreakdown;
                includeSavingsBreakdown = settings.ReportContent.IncludeSavingsBreakdown;
                includeBenefits = settings.ReportContent.IncludeBenefits;
                includeAiInsights = settings.ReportContent.IncludeAiInsights;
                interimBudgetReportsEnabled = settings.InterimBudgetReportsEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSavingFinancialSettings = false;
            }
        }

        private void OnThemeChanged()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
