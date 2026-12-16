using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools
{
    /// <summary>
    /// Exposes Capitec Bank operations as AI-callable tools.
    /// </summary>
    public sealed class CapitecBankToolProvider : IAgentToolProvider
    {
        private readonly ICapitecBankService _service;
        private readonly ILogger<CapitecBankToolProvider> _logger;

        public CapitecBankToolProvider(
            ICapitecBankService service,
            ILogger<CapitecBankToolProvider> logger)
        {
            _service = service;
            _logger = logger;
        }

        public string CapabilityKey => TransactionsCapability.Key;

        public IReadOnlyList<AgentTool> GetTools() =>
        [
            new AgentTool(TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionsAsync, "GetCapitecTransactions")),
            new AgentTool(TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionSummariesAsync, "GetCapitecTransactionSummaries"))
        ];

        [Description("Gets the user's imported Capitec Bank accounts, including account numbers and account types.")]
        private async Task<string> GetAccountsAsync(
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Tool invoked: Capitec.GetAccounts");

            var accounts = await _service.GetAccountsAsync(cancellationToken);

            _logger.LogDebug("Capitec.GetAccounts returned {Count} account(s).", accounts.Count);

            return Serialize(accounts.Select(a => new { a.AccountNumber, a.AccountType }));
        }

        [Description(
            "Gets Capitec Bank transactions matching the supplied filter. " +
            "All filter fields are optional — omit any field to apply no restriction for that dimension. " +
            "Supports filtering by account, date range, description keyword, classification, " +
            "money in/out/fee ranges, balance range, and sort order.")]
        private async Task<string> GetTransactionsAsync(
            [Description("Filter and sort options for Capitec transactions. All fields are optional.")]
            CapitecBankTransactionFilter filter,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Tool invoked: Capitec.GetTransactions. Filter: AccountNumber={AccountNumber} FromDate={FromDate} ToDate={ToDate} Description={Description} Classification={Classification}",
                filter.AccountNumber,
                filter.FromDate,
                filter.ToDate,
                filter.Description,
                filter.Classification);

            var transactions = await _service.GetTransactionsAsync(filter, cancellationToken);

            _logger.LogDebug("Capitec.GetTransactions returned {Count} transaction(s).", transactions.Count);

            return Serialize(transactions.Select(t => new
            {
                Provider = "capitec",
                t.Id,
                t.AccountNumber,
                t.Date,
                t.Description,
                t.Classification,
                t.MoneyIn,
                t.MoneyOut,
                t.Fee,
                t.Balance
            }));
        }

        [Description(
            "Gets categorised Capitec Bank transaction summaries (money in, money out, fees, net movement). " +
            "Use this to answer questions about spending patterns, income totals, or financial health. " +
            "All filter fields are optional.")]
        private async Task<string> GetTransactionSummariesAsync(
            [Description("Filter options for Capitec transaction summaries. All fields are optional.")]
            CapitecBankTransactionFilter filter,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Tool invoked: Capitec.GetTransactionSummaries. Filter: AccountNumber={AccountNumber} FromDate={FromDate} ToDate={ToDate}",
                filter.AccountNumber,
                filter.FromDate,
                filter.ToDate);

            var summaries = await _service.GetTransactionSummariesAsync(filter, cancellationToken);

            _logger.LogDebug("Capitec.GetTransactionSummaries returned {Count} summary group(s).", summaries.Count);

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
                new AgentTool(AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetAccountsAsync, "GetCapitecAccounts"))
            ];
        }
    }
}
