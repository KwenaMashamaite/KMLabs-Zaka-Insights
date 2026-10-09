using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using KMLabs.ZakaInsights.Domain.Financial;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Seeding
{
    /// <summary>Synchronizes the application-managed catalog of built-in transfer rules.</summary>
    public static class SystemTransferRuleSeeder
    {
        /// <summary>Synchronizes system transfer rules for synchronous database initialization.</summary>
        /// <param name="context">The database context being initialized.</param>
        /// <param name="operationsPerformed">Whether migrations or creation changed the database.</param>
        public static void Seed(DbContext context, bool operationsPerformed)
        {
            var existingRules = context.Set<SystemTransferRule>()
                .ToList();

            Synchronize(context, existingRules);
            context.SaveChanges();
        }

        /// <summary>Synchronizes system transfer rules for asynchronous database initialization.</summary>
        /// <param name="context">The database context being initialized.</param>
        /// <param name="operationsPerformed">Whether migrations or creation changed the database.</param>
        /// <param name="ct">Stops the synchronization when cancellation is requested.</param>
        /// <returns>A task that completes after the catalog has been synchronized.</returns>
        public static async Task SeedAsync(
            DbContext context,
            bool operationsPerformed,
            CancellationToken ct)
        {
            var existingRules = await context.Set<SystemTransferRule>()
                .ToListAsync(ct);

            Synchronize(context, existingRules);
            await context.SaveChangesAsync(ct);
        }

        private static void Synchronize(
            DbContext context,
            IReadOnlyCollection<SystemTransferRule> existingRules)
        {
            var requiredRules = CreateRules();
            var requiredKeys = requiredRules
                .Select(rule => rule.Key)
                .ToHashSet(StringComparer.Ordinal);
            var existingByKey = existingRules
                .ToDictionary(rule => rule.Key, StringComparer.Ordinal);

            foreach (var obsoleteRule in existingRules.Where(rule => !requiredKeys.Contains(rule.Key)))
            {
                context.Remove(obsoleteRule);
            }

            foreach (var requiredRule in requiredRules)
            {
                if (!existingByKey.TryGetValue(requiredRule.Key, out var existingRule))
                {
                    context.Add(requiredRule);
                    continue;
                }

                existingRule.Name = requiredRule.Name;
                existingRule.Provider = requiredRule.Provider;
                existingRule.Type = requiredRule.Type;
                existingRule.SourcePattern = requiredRule.SourcePattern;
                existingRule.DestinationPattern = requiredRule.DestinationPattern;
                existingRule.MatchRequirements = requiredRule.MatchRequirements;
            }
        }

        private static IReadOnlyList<SystemTransferRule> CreateRules()
        {
            return
            [
                new SystemTransferRule
                {
                    Key = "capitec-account-transfer",
                    Name = "Banking app account transfer",
                    Provider = "Capitec",
                    Type = TransferRuleType.InterAccount,
                    SourcePattern = "Money out: Banking App Transfer To … : Transfer …",
                    DestinationPattern = "Money in: Banking App Transfer Received From … : Transfer …",
                    MatchRequirements = "Same date and amount, different accounts, with compatible account and transfer references."
                },
                new SystemTransferRule
                {
                    Key = "discovery-account-transfer",
                    Name = "Inter-account transfer",
                    Provider = "Discovery",
                    Type = TransferRuleType.InterAccount,
                    SourcePattern = "Money out: Inter account transfer to account …",
                    DestinationPattern = "Money in: Inter account transfer from account …",
                    MatchRequirements = "Same date and amount, different accounts, with reciprocal account suffixes."
                },
                new SystemTransferRule
                {
                    Key = "discovery-debit-order-transfer",
                    Name = "Debit order between accounts",
                    Provider = "Discovery",
                    Type = TransferRuleType.InterAccount,
                    SourcePattern = "Money out in the Debit Order category",
                    DestinationPattern = "Money in in the Debit Order category",
                    MatchRequirements = "Same date and amount, different accounts, with compatible Discbank account references when supplied."
                },
                new SystemTransferRule
                {
                    Key = "discovery-interest-cashback-adjustment",
                    Name = "Interest cashback adjustment",
                    Provider = "Discovery",
                    Type = TransferRuleType.InterAccount,
                    SourcePattern = "Money out: …% Dynamic Interest Cashback Adjustment At",
                    DestinationPattern = "Money in: …%",
                    MatchRequirements = "Same account, date, amount and percentage in the Adjustment or Reward category."
                },
                new SystemTransferRule
                {
                    Key = "discovery-credit-card-overdue-payment",
                    Name = "Credit-card overdue payment",
                    Provider = "Discovery",
                    Type = TransferRuleType.InterAccount,
                    SourcePattern = "Money out: Transfer from available balance to account …",
                    DestinationPattern = "Money in: Payment of overdue amount",
                    MatchRequirements = "Same date and amount, different accounts, with the destination account suffix in the source description."
                },
                new SystemTransferRule
                {
                    Key = "capitec-discovery-external-payment",
                    Name = "Discovery Bank external payment",
                    Provider = "Capitec → Discovery",
                    Type = TransferRuleType.CrossBank,
                    SourcePattern = "Capitec money out: Banking App External Payment: Discovery Bank Acc",
                    DestinationPattern = "Discovery money in",
                    MatchRequirements = "Same amount, received from the payment date through seven days later."
                }
            ];
        }
    }
}
