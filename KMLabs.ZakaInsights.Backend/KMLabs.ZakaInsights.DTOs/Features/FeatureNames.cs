namespace KMLabs.ZakaInsights.DTOs.Features
{
    /// <summary>
    /// Defines the feature names shared by configuration, backend enforcement and client applications.
    /// </summary>
    public static class FeatureNames
    {
        /// <summary>Gets the feature name for native Google sign-in and registration.</summary>
        public const string MobileGoogleAuthentication = nameof(MobileGoogleAuthentication);

        /// <summary>Gets the feature name for reasoning-enhanced budget reports.</summary>
        public const string AdvancedBudgetReports = nameof(AdvancedBudgetReports);

        /// <summary>Gets the feature name for customer-requested document emails.</summary>
        public const string OnDemandDocumentEmails = nameof(OnDemandDocumentEmails);

        /// <summary>Gets the feature name for processing queued email deliveries.</summary>
        public const string EmailQueueProcessing = nameof(EmailQueueProcessing);

        /// <summary>Gets the feature name for processing queued budget background work.</summary>
        public const string BudgetBackgroundQueueProcessing = nameof(BudgetBackgroundQueueProcessing);

        /// <summary>Gets the feature name for automatic budget-period creation.</summary>
        public const string BudgetCreationJob = nameof(BudgetCreationJob);

        /// <summary>Gets the feature name for scheduled completed-budget report delivery.</summary>
        public const string BudgetDocumentDeliveryJob = nameof(BudgetDocumentDeliveryJob);

        /// <summary>Gets the feature name for scheduled payslip upload reminders.</summary>
        public const string PaySlipUploadReminderJob = nameof(PaySlipUploadReminderJob);

        /// <summary>Gets every feature that must have an explicit configured state.</summary>
        public static IReadOnlyCollection<string> All { get; } =
            Array.AsReadOnly(
            [
                MobileGoogleAuthentication,
                AdvancedBudgetReports,
                OnDemandDocumentEmails,
                EmailQueueProcessing,
                BudgetBackgroundQueueProcessing,
                BudgetCreationJob,
                BudgetDocumentDeliveryJob,
                PaySlipUploadReminderJob
            ]);

        /// <summary>Gets all feature names that may be exposed to authenticated clients.</summary>
        public static IReadOnlyCollection<string> ClientVisible { get; } =
            Array.AsReadOnly([AdvancedBudgetReports, OnDemandDocumentEmails]);
    }
}
