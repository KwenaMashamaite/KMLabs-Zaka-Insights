using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.EntityFrameworkCore;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes transaction matching and naming rules and proposed rule changes.</summary>
public sealed class TransactionRulesToolProvider : IAgentToolProvider
{
    private readonly IFinancialDataService _service;
    private readonly CapitecBankDbContext _capitec;
    private readonly DiscoveryBankDbContext _discovery;
    private readonly TransfersDbContext _transfers;

    /// <summary>Initializes a new instance of the <see cref="TransactionRulesToolProvider"/> class.</summary>
    /// <param name="service">The financial data service for the signed-in user.</param>
    /// <param name="capitec">The scoped Capitec database.</param>
    /// <param name="discovery">The scoped Discovery database.</param>
    /// <param name="transfers">The scoped transfer rule database.</param>
    public TransactionRulesToolProvider(IFinancialDataService service, CapitecBankDbContext capitec,
        DiscoveryBankDbContext discovery, TransfersDbContext transfers)
    {
        _service = service;
        _capitec = capitec;
        _discovery = discovery;
        _transfers = transfers;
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
            new AgentTool(TransactionsCapability.Rules, TransactionsCapability.Operations.RulesSystemTransfers, AgentPermissionKind.Read, AIFunctionFactory.Create(GetSystemTransferRulesAsync)),
            RuleWrite<ChatTransferRuleWriteRequest>(TransactionsCapability.Operations.CreateTransferRule,
                AgentMutationKind.Create, AIFunctionFactory.Create(CreateTransferRuleSchema, "CreateCustomTransferRule"),
                PrepareCreateTransferRuleAsync, _ => _transfers),
            RuleWrite<ChatTransferRuleWriteRequest>(TransactionsCapability.Operations.UpdateTransferRule,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdateTransferRuleSchema, "UpdateCustomTransferRule"),
                PrepareUpdateTransferRuleAsync, _ => _transfers),
            RuleWrite<ChatTransferRuleTarget>(TransactionsCapability.Operations.DeleteTransferRule,
                AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteTransferRuleSchema, "DeleteCustomTransferRule"),
                PrepareDeleteTransferRuleAsync, _ => _transfers),
            RuleWrite<ChatNameRuleEditRequest>(TransactionsCapability.Operations.UpdateNameRule,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdateNameRuleSchema, "UpdateTransactionNameRule"),
                PrepareUpdateNameRuleAsync, request => BankDatabase(request.Target?.Provider)),
            RuleWrite<ChatProviderRuleTarget>(TransactionsCapability.Operations.DeleteNameRule,
                AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteNameRuleSchema, "DeleteTransactionNameRule"),
                PrepareDeleteNameRuleAsync, request => BankDatabase(request.Provider)),
            RuleWrite<ChatProviderRuleTarget>(TransactionsCapability.Operations.DeleteCategoryOverrideRule,
                AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteCategoryOverrideRuleSchema, "DeleteCategoryOverrideRule"),
                PrepareDeleteOverrideRuleAsync, request => BankDatabase(request.Provider))
        ];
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

    private AgentTool RuleWrite<T>(string key, AgentMutationKind kind, AIFunction schema,
        Func<T, CancellationToken, Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?>> prepare,
        Func<T, DbContext?> context) where T : class
    {
        return new AgentTool(TransactionsCapability.Rules, key, AgentPermissionKind.Write, schema,
            new AgentToolPermissionRequirement(TransactionsCapability.Activity,
                TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read))
        {
            WriteContract = new AgentWriteContract(kind,
                async (arguments, ct) => Read<T>(arguments) is { } request ? (await prepare(request, ct))?.Plan : null,
                async (arguments, stateToken, ct) =>
                {
                    if (Read<T>(arguments) is not { } request || context(request) is not { } database)
                    {
                        return false;
                    }

                    await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    var approved = await prepare(request, ct);
                    if (approved is not { } current || current.Plan.StateToken != stateToken || !await current.Commit(ct))
                    {
                        return false;
                    }

                    await transaction.CommitAsync(ct);
                    return true;
                })
        };
    }

    private Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareCreateTransferRuleAsync(
        ChatTransferRuleWriteRequest request, CancellationToken ct)
    {
        return request.RuleId is null ? PrepareTransferRuleAsync(request, ct)
            : Task.FromResult<(AgentWritePlan, Func<CancellationToken, Task<bool>>)?> (null);
    }

    private Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareUpdateTransferRuleAsync(
        ChatTransferRuleWriteRequest request, CancellationToken ct)
    {
        return request.RuleId is > 0 ? PrepareTransferRuleAsync(request, ct)
            : Task.FromResult<(AgentWritePlan, Func<CancellationToken, Task<bool>>)?> (null);
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareTransferRuleAsync(
        ChatTransferRuleWriteRequest request, CancellationToken ct)
    {
        if (!Text(request.Name) || await LoadAsync(request.Source, ct) is not { } source ||
            await LoadAsync(request.Destination, ct) is not { } destination ||
            !Ordinary(source.Record) || !Ordinary(destination.Record) ||
            source.Record.MoneyOut is not { } debit || debit == 0m ||
            destination.Record.MoneyIn is not { } credit || credit <= 0m ||
            (source.Provider == destination.Provider && source.Record.AccountNumber == destination.Record.AccountNumber))
        {
            return null;
        }

        var previous = request.RuleId is int id
            ? (await _service.GetTransferRulesAsync(ct)).SingleOrDefault(rule => rule.Id == id) : null;
        if (request.RuleId.HasValue && (previous is null || previous.ApplyToExistingTransactions))
        {
            return null;
        }

        var endpoint = new SaveZInTransferRuleRequest(request.Name.Trim(),
            source.Provider == destination.Provider ? TransferRuleType.InterAccount : TransferRuleType.CrossBank,
            source.Provider, source.Record.AccountNumber, source.Record.Id,
            destination.Provider, destination.Record.AccountNumber, destination.Record.Id,
            ApplyToExistingTransactions: false, ApplyToFutureTransactions: true);
        var preview = new AgentWritePlan(previous is null ? endpoint.Name : $"{previous.Name} (#{previous.Id})",
            [
                $"{(previous is null ? "Create" : "Update")} a custom rule: {endpoint.Name}.",
                $"Outgoing example: {TargetLabel(source)}.",
                $"Incoming example: {TargetLabel(destination)}.",
                previous is null ? "Apply to future transactions only. Bank records and funds are not changed."
                    : "Previously matched transactions may be classified differently in reports; bank records and funds are not changed."
            ], Fingerprint(new { Previous = previous, Source = source.Record, Destination = destination.Record, Request = endpoint }));
        return (preview, async token =>
        {
            if (previous is null)
            {
                return (await _service.CreateTransferRuleAsync(endpoint, token)).Id > 0;
            }

            return (await _service.UpdateTransferRuleAsync(previous.Id, endpoint, token)).Id == previous.Id;
        });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareDeleteTransferRuleAsync(
        ChatTransferRuleTarget request, CancellationToken ct)
    {
        if (request.RuleId <= 0)
        {
            return null;
        }

        var rule = (await _service.GetTransferRulesAsync(ct)).SingleOrDefault(value => value.Id == request.RuleId);
        if (rule is null || rule.ApplyToExistingTransactions)
        {
            return null;
        }

        return (new AgentWritePlan($"{rule.Name} (#{rule.Id})",
            ["Delete this one future-only custom transfer rule.", "Previously matched transactions may be classified differently in reports; bank records and funds are not changed."],
            Fingerprint(rule)), async token =>
            {
                await _service.DeleteTransferRuleAsync(rule.Id, token);
                return true;
            });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareUpdateNameRuleAsync(
        ChatNameRuleEditRequest request, CancellationToken ct)
    {
        if (!Text(request.Name) || await LoadSingleNameRuleAsync(request.Target, ct) is not { } rule)
        {
            return null;
        }

        var name = request.Name.Trim();
        if (name == rule.Name && request.ApplyToFutureTransactions == rule.ApplyToFutureTransactions)
        {
            return null;
        }

        return (new AgentWritePlan($"{rule.Provider} name rule #{rule.Id}",
            [$"Name: {rule.Name} → {name}", $"Known affected transaction: #{rule.TransactionId}.",
             request.ApplyToFutureTransactions ? "Apply this name to future matching transactions, too." : "Keep this rule specific to the selected transaction."],
            Fingerprint(rule)), async token =>
            {
                await _service.UpdateTransactionNameRuleAsync(rule.Provider, rule.Id, new(name, request.ApplyToFutureTransactions), token);
                return true;
            });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareDeleteNameRuleAsync(
        ChatProviderRuleTarget request, CancellationToken ct)
    {
        if (await LoadSingleNameRuleAsync(request, ct) is not { } rule)
        {
            return null;
        }

        return (new AgentWritePlan($"{rule.Provider} name rule #{rule.Id}",
            [$"Remove the saved name {rule.Name} from transaction #{rule.TransactionId}.",
             "This restores that transaction’s original display name without deleting the bank record."], Fingerprint(rule)),
            async token =>
            {
                await _service.DeleteTransactionNameRuleAsync(rule.Provider, rule.Id, token);
                return true;
            });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareDeleteOverrideRuleAsync(
        ChatProviderRuleTarget request, CancellationToken ct)
    {
        var provider = FinancialProviders.Resolve(request.Provider);
        if (provider is null || request.RuleId <= 0)
        {
            return null;
        }

        var rule = (await _service.GetTransactionOverrideRulesAsync(ct)).SingleOrDefault(value =>
            value.Id == request.RuleId && FinancialProviders.Resolve(value.Provider)?.Key == provider.Key);
        if (rule is null)
        {
            return null;
        }

        return (new AgentWritePlan($"{provider.Name} category rule #{rule.Id}",
            [$"Remove the future override from {rule.Category} to {rule.OverrideCategory}.",
             "Previously imported transactions are unchanged."], Fingerprint(rule)), async token =>
             {
                 await _service.DeleteTransactionOverrideRuleAsync(provider.Name, rule.Id, token);
                 return true;
             });
    }

    private async Task<ZInTransactionNameRule?> LoadSingleNameRuleAsync(ChatProviderRuleTarget? request, CancellationToken ct)
    {
        var provider = FinancialProviders.Resolve(request?.Provider);
        if (request is null || provider is null || request.RuleId <= 0)
        {
            return null;
        }

        // The existing app applies global name-rule edits/deletions retroactively. Do not expose those through Chat.
        return (await _service.GetTransactionNameRulesAsync(ct)).SingleOrDefault(rule =>
            rule.Id == request.RuleId && rule.TransactionId.HasValue &&
            FinancialProviders.Resolve(rule.Provider)?.Key == provider.Key);
    }

    private DbContext? BankDatabase(string? value)
    {
        return FinancialProviders.Resolve(value)?.Key switch
        {
            FinancialProviders.CapitecKey => _capitec,
            FinancialProviders.DiscoveryKey => _discovery,
            _ => null
        };
    }

    private static string Fingerprint<T>(T state) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state, JsonSerializerOptions.Web)));

    [Description("Propose creating a future-only custom transfer matching rule using two exact owned examples. This does not transfer funds.")]
    private static string CreateTransferRuleSchema(ChatTransferRuleWriteRequest request) => throw DirectInvocation();

    [Description("Propose an edit to one exact, existing future-only custom transfer matching rule. This does not transfer funds.")]
    private static string UpdateTransferRuleSchema(ChatTransferRuleWriteRequest request) => throw DirectInvocation();

    [Description("Propose deleting one exact future-only custom transfer matching rule by ID. Does not change transactions.")]
    private static string DeleteTransferRuleSchema(ChatTransferRuleTarget request) => throw DirectInvocation();

    [Description("Propose updating a name rule that is currently attached to a single owned transaction. Global retroactive rules are excluded.")]
    private static string UpdateNameRuleSchema(ChatNameRuleEditRequest request) => throw DirectInvocation();

    [Description("Propose deleting the name rule of a single owned transaction. Global retroactive rules are excluded.")]
    private static string DeleteNameRuleSchema(ChatProviderRuleTarget request) => throw DirectInvocation();

    [Description("Propose deleting one future-facing category override rule by its exact provider and rule ID.")]
    private static string DeleteCategoryOverrideRuleSchema(ChatProviderRuleTarget request) => throw DirectInvocation();

    private async Task<TransactionScopeSnapshot?> LoadAsync(TransactionChatTarget? target, CancellationToken ct)
    {
        var provider = FinancialProviders.Resolve(target?.Provider);
        if (target is null || provider is null || target.Id <= 0 || target.Date.Year < 1900)
        {
            return null;
        }

        var day = DateTime.SpecifyKind(target.Date.Date, DateTimeKind.Utc);
        var query = await _service.QueryTransactionsAsync(provider.Name, new ZInTransactionFilter { FromDate = day, ToDate = day }, ct);
        var matches = query.Transactions.Where(item => item.Id == target.Id && item.Date.Date == day &&
            FinancialProviders.Resolve(item.Provider)?.Key == provider.Key).ToArray();
        if (matches is not [var record])
        {
            return null;
        }

        var familyId = record.ParentTransactionId ?? record.Id;
        var family = query.Transactions.Where(item => item.AccountNumber == record.AccountNumber &&
            (item.Id == familyId || item.ParentTransactionId == familyId)).OrderBy(item => item.Id).ToArray();
        return new TransactionScopeSnapshot(provider.Name, record, family);
    }

    private static T? Read<T>(AIFunctionArguments arguments) where T : class
    {
        if (!arguments.TryGetValue("request", out var value) || value is null)
        {
            return null;
        }

        try
        {
            return (value is JsonElement json ? json : JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web))
                .Deserialize<T>(JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool Ordinary(ZInTransaction record) => !record.IsSplitParent && record.ParentTransactionId is null;
    private static bool Text(string? value) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 120;
    private static decimal Amount(ZInTransaction transaction) => Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m);
    private static string Rand(decimal amount) => "R" + amount.ToString("N2", CultureInfo.InvariantCulture);
    private static string TargetLabel(TransactionScopeSnapshot scope) =>
        $"{scope.Provider} transaction #{scope.Record.Id} · {scope.Record.Date:yyyy-MM-dd} · {Rand(Amount(scope.Record))}";

    private static InvalidOperationException DirectInvocation() =>
        new("Transaction writes must use the server-controlled approval contract.");
}
