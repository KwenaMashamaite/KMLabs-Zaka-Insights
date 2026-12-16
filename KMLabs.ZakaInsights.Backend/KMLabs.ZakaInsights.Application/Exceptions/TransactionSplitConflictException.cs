namespace KMLabs.ZakaInsights.Application.Exceptions
{
    /// <summary>Indicates that a new split cannot replace lines saved since the transaction was opened.</summary>
    public sealed class TransactionSplitConflictException : InvalidOperationException
    {
        /// <summary>Creates the conflict reported when an expected unsplit transaction has saved lines.</summary>
        public TransactionSplitConflictException()
            : base("This transaction already has a split. Reopen it from the ledger to see the saved lines.")
        {
        }
    }
}
