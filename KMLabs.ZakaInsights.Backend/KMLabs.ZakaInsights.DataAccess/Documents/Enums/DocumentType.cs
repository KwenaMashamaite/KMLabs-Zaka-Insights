namespace KMLabs.ZakaInsights.DataAccess.Documents.Enums
{
    /// <summary>
    /// Identifies the kind of document stored by the application.
    /// </summary>
    public enum DocumentType
    {
        /// <summary>
        /// A bank statement document.
        /// </summary>
        Statement = 1,

        /// <summary>
        /// A transaction import document.
        /// </summary>
        TransactionFile = 2,

        /// <summary>
        /// A payslip document.
        /// </summary>
        PaySlip = 3,

        /// <summary>
        /// A generated report for a finalized budget period.
        /// </summary>
        BudgetDocument = 4,

        /// <summary>
        /// An employer-provided benefit statement.
        /// </summary>
        BenefitStatement = 5,

        /// <summary>A vehicle finance statement.</summary>
        CarFinanceStatement = 6
    }
}
