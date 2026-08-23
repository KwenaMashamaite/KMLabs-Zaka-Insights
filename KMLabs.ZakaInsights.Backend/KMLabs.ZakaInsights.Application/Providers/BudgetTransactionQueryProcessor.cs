using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;

namespace KMLabs.ZakaInsights.Application.Providers
{
    /// <summary>
    /// Applies the transaction eligibility rules shared by budget calculations.
    /// </summary>
    internal static class BudgetTransactionQueryProcessor
    {
        /// <summary>
        /// Excludes authoritative Capitec split parents because their child transactions
        /// already represent the full amount in budget calculations.
        /// </summary>
        /// <param name="transactions">The transactions returned by the provider.</param>
        /// <returns>The transactions that may contribute to a budget.</returns>
        public static IEnumerable<CapitecBankTransaction> ExcludeSplitParents(
            IEnumerable<CapitecBankTransaction> transactions)
        {
            var transactionList = transactions.ToList();
            var splitParentIds = transactionList
                .Where(transaction => transaction.ParentTransactionId.HasValue)
                .Select(transaction => transaction.ParentTransactionId!.Value)
                .ToHashSet();

            return transactionList.Where(transaction =>
                !transaction.IsSplitParent &&
                !splitParentIds.Contains(transaction.Id));
        }

        /// <summary>
        /// Excludes authoritative Discovery split parents because their child transactions
        /// already represent the full amount in budget calculations.
        /// </summary>
        /// <param name="transactions">The transactions returned by the provider.</param>
        /// <returns>The transactions that may contribute to a budget.</returns>
        public static IEnumerable<DiscoveryBankTransaction> ExcludeSplitParents(
            IEnumerable<DiscoveryBankTransaction> transactions)
        {
            var transactionList = transactions.ToList();
            var splitParentIds = transactionList
                .Where(transaction => transaction.ParentTransactionId.HasValue)
                .Select(transaction => transaction.ParentTransactionId!.Value)
                .ToHashSet();

            return transactionList.Where(transaction =>
                !transaction.IsSplitParent &&
                !splitParentIds.Contains(transaction.Id));
        }

    }
}
