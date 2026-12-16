using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>
    /// Exposes Discovery Bank operations as AI-callable tools.
    /// </summary>
    public sealed class DiscoveryBankToolProvider : IAgentToolProvider
    {
        private readonly IDiscoveryBankService _service;
        private readonly ILogger<DiscoveryBankToolProvider> _logger;

        public DiscoveryBankToolProvider(
            IDiscoveryBankService service,
            ILogger<DiscoveryBankToolProvider> logger)
        {
            _service = service;
            _logger = logger;
        }

        public string CapabilityKey => TransactionsCapability.Key;

        public IReadOnlyList<AgentTool> GetTools() =>
        [
            new AgentTool(TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionsAsync, "GetDiscoveryTransactions")),
            new AgentTool(TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionSummariesAsync, "GetDiscoveryTransactionSummaries"))
        ];

        [Description("Gets the user's imported Discovery Bank accounts, including account numbers and account types.")]
        private async Task<string> GetAccountsAsync(
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Tool invoked: Discovery.GetAccounts");

            var accounts = await _service.GetAccountsAsync(cancellationToken);

            _logger.LogDebug("Discovery.GetAccounts returned {Count} account(s).", accounts.Count);

            return Serialize(accounts.Select(a => new { a.AccountNumber, a.AccountType }));
        }

        [Description(
            "Gets Discovery Bank transactions matching the supplied filter. " +
            "All filter fields are optional — omit any field to apply no restriction for that dimension. " +
            "Supports filtering by account, date range, transaction type, card number, " +
            "details keyword, amount range, credit/debit direction, and sort order.")]
        private async Task<string> GetTransactionsAsync(
            [Description("Filter and sort options for Discovery Bank transactions. All fields are optional.")]
            DiscoveryBankTransactionFilter filter,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Tool invoked: Discovery.GetTransactions. Filter: AccountNumber={AccountNumber} FromDate={FromDate} ToDate={ToDate} Type={Type} IsCredit={IsCredit}",
                filter.AccountNumber,
                filter.FromDate,
                filter.ToDate,
                filter.Type,
                filter.IsCredit);

            var transactions = await _service.GetTransactionsAsync(filter, cancellationToken);

            _logger.LogDebug("Discovery.GetTransactions returned {Count} transaction(s).", transactions.Count);

            return Serialize(transactions.Select(t => new
            {
                Provider = "discovery",
                t.Id,
                t.AccountNumber,
                t.Date,
                t.Type,
                t.Details,
                t.Amount,
                t.IsCredit,
                t.CardNumberMasked
            }));
        }

        [Description(
            "Gets categorised Discovery Bank transaction summaries (money in, money out, net movement). " +
            "Use this to answer questions about spending patterns, income totals, or financial health. " +
            "All filter fields are optional.")]
        private async Task<string> GetTransactionSummariesAsync(
            [Description("Filter options for Discovery Bank transaction summaries. All fields are optional.")]
            DiscoveryBankTransactionFilter filter,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Tool invoked: Discovery.GetTransactionSummaries. Filter: AccountNumber={AccountNumber} FromDate={FromDate} ToDate={ToDate}",
                filter.AccountNumber,
                filter.FromDate,
                filter.ToDate);

            var summaries = await _service.GetTransactionSummariesAsync(filter, cancellationToken);

            _logger.LogDebug("Discovery.GetTransactionSummaries returned {Count} summary group(s).", summaries.Count);

            return Serialize(summaries.Select(s => new
            {
                s.Name,
                s.Total,
                Items = s.Items.Select(i => new { i.Name, i.Amount })
            }));
        }

        private static string Serialize<T>(IEnumerable<T> data)
        {
            var list = data.ToList();
            return list.Count == 0
                ? "No data found for the supplied filter."
                : JsonSerializer.Serialize(list);
        }
        internal IReadOnlyList<AgentTool> GetAccountTools()
        {
            return [
                new AgentTool(AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetAccountsAsync, "GetDiscoveryAccounts"))
            ];
        }
    }
}
