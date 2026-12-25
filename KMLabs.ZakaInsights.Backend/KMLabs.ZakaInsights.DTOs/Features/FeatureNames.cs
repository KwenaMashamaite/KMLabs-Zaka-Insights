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

        /// <summary>Gets the feature name for retaining uploaded payslip files.</summary>
        public const string PersistPaySlipDocuments = nameof(PersistPaySlipDocuments);

        /// <summary>Gets the feature name for retaining uploaded bank statement files.</summary>
        public const string PersistBankStatementDocuments = nameof(PersistBankStatementDocuments);

        /// <summary>Gets the feature name for retaining transaction import files.</summary>
        public const string PersistTransactionImportDocuments = nameof(PersistTransactionImportDocuments);

        /// <summary>Gets the feature name for retaining uploaded benefit statement files.</summary>
        public const string PersistBenefitStatementDocuments = nameof(PersistBenefitStatementDocuments);

        /// <summary>Gets the feature name for retaining uploaded car finance statements.</summary>
        public const string PersistCarFinanceStatementDocuments = nameof(PersistCarFinanceStatementDocuments);

        /// <summary>Gets the feature name for retaining generated budget report files.</summary>
        public const string PersistBudgetReportDocuments = nameof(PersistBudgetReportDocuments);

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
                PaySlipUploadReminderJob,
                PersistPaySlipDocuments,
                PersistBankStatementDocuments,
                PersistTransactionImportDocuments,
                PersistBenefitStatementDocuments,
                PersistCarFinanceStatementDocuments,
                PersistBudgetReportDocuments
            ]);

        /// <summary>Gets all feature names that may be exposed to authenticated clients.</summary>
        public static IReadOnlyCollection<string> ClientVisible { get; } =
            Array.AsReadOnly(
            [
                AdvancedBudgetReports,
                OnDemandDocumentEmails,
                PersistPaySlipDocuments,
                PersistBankStatementDocuments,
                PersistTransactionImportDocuments,
                PersistBenefitStatementDocuments,
                PersistCarFinanceStatementDocuments,
                PersistBudgetReportDocuments
            ]);
    }
}
