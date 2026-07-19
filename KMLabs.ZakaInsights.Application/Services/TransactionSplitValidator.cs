using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Services
{
    internal static class TransactionSplitValidator
    {
        internal static void EnsureCanSplit(int? parentTransactionId)
        {
            if (parentTransactionId.HasValue)
                throw new InvalidOperationException("A split child transaction cannot be split again.");
        }

        internal static (decimal? MoneyIn, decimal? MoneyOut) PreserveCapitecDirection(
            decimal? parentMoneyIn,
            decimal? parentMoneyOut,
            decimal childAmount)
        {
            if (parentMoneyIn.HasValue && parentMoneyIn.Value != 0m)
                return (childAmount, null);

            if ((parentMoneyOut.HasValue && parentMoneyOut.Value != 0m) || !parentMoneyIn.HasValue)
                return (null, -childAmount);

            throw new InvalidOperationException("The parent transaction does not have a debit or credit direction.");
        }

        internal static IReadOnlyList<ValidatedTransactionSplitChild> Validate(
            decimal parentAmount,
            IReadOnlyList<SaveZInTransactionSplitChildRequest>? children)
        {
            if (parentAmount <= 0m)
                throw new InvalidOperationException("Only transactions with a positive absolute amount can be split.");

            if (children == null || children.Count < 2)
                throw new InvalidOperationException("A transaction split requires at least two child transactions.");

            var validated = children.Select((child, index) => ValidateChild(child, index)).ToList();
            if (validated.Sum(child => child.Amount) != parentAmount)
                throw new InvalidOperationException("The child transaction amounts must exactly equal the parent transaction amount.");

            return validated;
        }

        private static ValidatedTransactionSplitChild ValidateChild(
            SaveZInTransactionSplitChildRequest child,
            int index)
        {
            var description = Clean(child.Description);
            if (description == null)
                throw new InvalidOperationException($"A description is required for split child {index + 1}.");
            if (description.Length > 500)
                throw new InvalidOperationException($"The description for split child {index + 1} cannot exceed 500 characters.");

            var category = Clean(child.Category);
            if (category == null)
                throw new InvalidOperationException($"A category is required for split child {index + 1}.");
            if (category.Length > 200)
                throw new InvalidOperationException($"The category for split child {index + 1} cannot exceed 200 characters.");

            if (child.Amount <= 0m || decimal.Round(child.Amount, 2) != child.Amount)
                throw new InvalidOperationException($"The amount for split child {index + 1} must be positive and use no more than two decimal places.");

            return new ValidatedTransactionSplitChild(description, child.Amount, category);
        }

        private static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    internal sealed record ValidatedTransactionSplitChild(
        string Description,
        decimal Amount,
        string Category);
}
