using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes provider-neutral account, transaction, credit, and financial-rule data.</summary>
public sealed class FinancialDataToolProvider : IAgentToolProvider
{
    private readonly IFinancialDataService _service;

    /// <summary>Initializes a new instance of the <see cref="FinancialDataToolProvider"/> class.</summary>
    /// <param name="service">The aggregate financial-data service for the signed-in user.</param>
    public FinancialDataToolProvider(IFinancialDataService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => TransactionsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesOverrideHistory, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionOverrideHistoryAsync)),
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesOverride, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionOverrideRulesAsync)),
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesNames, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransactionNameRulesAsync)),
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesTransfers, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTransferRulesAsync)),
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesSystemTransfers, AgentPermissionKind.Read, AIFunctionFactory.Create(GetSystemTransferRulesAsync))
        ];
    }

    [Description("Gets all imported accounts across every supported financial provider, including provider, account identity, type, balance, and available account metadata.")]
    private async Task<string> GetAllAccountsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetAccountsAsync(cancellationToken));
    }

    [Description("Gets current-month credit utilization, balance history, target, and available credit for one imported credit account.")]
    private async Task<string> GetCreditUtilizationAsync(
        [Description("The financial provider key.")] string provider,
        [Description("The imported account number.")] string accountNumber,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetCreditUtilizationAsync(provider, accountNumber, cancellationToken));
    }

    [Description("Gets the category and description override history recorded for one imported transaction.")]
    private async Task<string> GetTransactionOverrideHistoryAsync(
        [Description("The financial provider key.")] string provider,
        [Description("The transaction identifier.")] int transactionId,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetTransactionOverrideHistoryAsync(provider, transactionId, cancellationToken));
    }

    [Description("Gets all active category override rules applied to future imported transactions.")]
    private async Task<string> GetTransactionOverrideRulesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetTransactionOverrideRulesAsync(cancellationToken));
    }

    [Description("Gets all saved transaction-name assignments across providers.")]
    private async Task<string> GetTransactionNameRulesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetTransactionNameRulesAsync(cancellationToken));
    }

    [Description("Gets the user's custom transfer-matching rules, including source and destination accounts, descriptions, categories, type, and scope.")]
    private async Task<string> GetTransferRulesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetTransferRulesAsync(cancellationToken));
    }

    [Description("Gets built-in system transfer-matching rules and whether each rule is currently enabled for the user.")]
    private async Task<string> GetSystemTransferRulesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetSystemTransferRulesAsync(cancellationToken));
    }
    internal IReadOnlyList<AgentTool> GetAccountTools()
    {
        return [
            new AgentTool(AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetAllAccountsAsync)),
            new AgentTool(AccountsCapability.Credit, AccountsCapability.Operations.CreditUtilization, AgentPermissionKind.Read, AIFunctionFactory.Create(GetCreditUtilizationAsync))
        ];
    }
}
