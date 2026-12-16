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

/// <summary>Exposes provider-neutral account, transaction, credit, and financial-rule data.</summary>
public sealed class FinancialDataToolProvider : IAgentToolProvider
{
    private readonly IFinancialDataService _service;
    private readonly CapitecBankDbContext _capitec;
    private readonly DiscoveryBankDbContext _discovery;
    private readonly TransfersDbContext _transfers;

    /// <summary>Initializes a new instance of the <see cref="FinancialDataToolProvider"/> class.</summary>
    /// <param name="service">The aggregate financial-data service for the signed-in user.</param>
    /// <param name="capitec">The scoped Capitec transaction database.</param>
    /// <param name="discovery">The scoped Discovery transaction database.</param>
    /// <param name="transfers">The scoped custom transfer rules database.</param>
    public FinancialDataToolProvider(IFinancialDataService service, CapitecBankDbContext capitec,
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
            Value(TransactionsCapability.Operations.RenameTransaction, "RenameTransaction", "Display name",
                transaction => transaction.NameOverride ?? transaction.Description,
                async (provider, id, value, ct) => (await _service.UpdateTransactionNameAsync(provider, id, new(value, false, false), ct)).Id == id),
            Value(TransactionsCapability.Operations.SetDescription, "SetTransactionDescription", "Description",
                transaction => transaction.Description,
                async (provider, id, value, ct) => (await _service.UpdateTransactionDescriptionOverrideAsync(provider, id, new(value, false), ct)).Id == id),
            Clear(TransactionsCapability.Operations.ClearDescription, "ClearTransactionDescription", "Description",
                transaction => transaction.DescriptionOverride, transaction => transaction.OriginalDescription,
                async (provider, id, ct) => (await _service.ClearTransactionDescriptionOverrideAsync(provider, id, false, ct)).Id == id),
            Value(TransactionsCapability.Operations.SetCategory, "SetTransactionCategory", "Category",
                transaction => transaction.Category,
                async (provider, id, value, ct) => (await _service.UpdateTransactionCategoryOverrideAsync(provider, id, new(value, false, false), ct)).Id == id),
            Clear(TransactionsCapability.Operations.ClearCategory, "ClearTransactionCategory", "Category",
                transaction => transaction.CategoryOverride, transaction => transaction.OriginalCategory,
                async (provider, id, ct) => (await _service.ClearTransactionCategoryOverrideAsync(provider, id, false, ct)).Id == id),
            Write<TransactionChatSplitRequest>(TransactionsCapability.Splits, TransactionsCapability.Operations.CreateSplit,
                AgentMutationKind.Create, AIFunctionFactory.Create(CreateSplitSchema, "CreateTransactionSplit"),
                request => request.Target, PrepareCreateSplit, async (scope, request, ct) =>
                    (await _service.SaveTransactionSplitAsync(scope.Provider, scope.Record.Id, new(request.Children), ct)).Count == request.Children.Count),
            Write<TransactionChatSplitEdit>(TransactionsCapability.Splits, TransactionsCapability.Operations.UpdateSplit,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdateSplitSchema, "UpdateTransactionSplitPart"),
                request => request.Target, PrepareUpdateSplit, async (scope, request, ct) =>
                    (await _service.UpdateSplitTransactionAsync(scope.Provider, scope.Record.Id, request.Changes, ct)).Id == scope.Record.Id),
            Write<TransactionChatTarget>(TransactionsCapability.Splits, TransactionsCapability.Operations.RevertSplit,
                AgentMutationKind.Delete, AIFunctionFactory.Create(RevertSplitSchema, "RevertTransactionSplit"),
                request => request, PrepareRevertSplit, async (scope, _, ct) =>
                    (await _service.RevertTransactionSplitAsync(scope.Provider, scope.Record.Id, ct)).Id == scope.Record.Id),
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

    [Description("Gets all imported accounts across every supported financial provider, including provider, account identity, type, balance, and available account metadata.")]
    private async Task<string> GetAllAccountsAsync(CancellationToken cancellationToken = default)
    {
        var accounts = await _service.GetAccountsAsync(cancellationToken);
        return JsonSerializer.Serialize(accounts.Select(account => new
        {
            account.Provider, AccountSuffix = AccountSuffix(account.AccountNumber), account.AccountType, account.Kind,
            Name = SafeAccountName(account), account.CurrentBalance, account.OpeningBalance, account.AvailableBalance,
            account.StatementFromDate, account.StatementToDate, account.CreditLimit, account.MinimumAmountDue,
            account.FullPaymentDue, account.PaymentDate, account.NoticePeriodDays, account.CreditInterestRatePercent,
            account.StatementMonths, account.StatementHistory
        }));
    }

    [Description("Gets current-month credit utilization, balance history, target, and available credit for one imported credit account.")]
    private async Task<string> GetCreditUtilizationAsync(
        [Description("The financial provider key.")] string provider,
        [Description("The last four characters shown in the account portfolio, not the full account number.")] string accountSuffix,
        CancellationToken cancellationToken = default)
    {
        var selected = await LoadAccountAsync(new ChatAccountTarget(provider, accountSuffix), cancellationToken);
        if (selected is not { Kind: ZInAccountKind.Credit })
        {
            return JsonSerializer.Serialize(new { Error = "An exact eligible credit account was not found." });
        }

        return JsonSerializer.Serialize(await _service.GetCreditUtilizationAsync(provider, selected.AccountNumber, cancellationToken));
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
            new AgentTool(AccountsCapability.Credit, AccountsCapability.Operations.CreditUtilization, AgentPermissionKind.Read, AIFunctionFactory.Create(GetCreditUtilizationAsync)),
            AccountWrite<ChatRenameAccountRequest>(AccountsCapability.Portfolio, AccountsCapability.Operations.RenameAccount,
                AIFunctionFactory.Create(RenameAccountSchema, "RenameImportedAccount"), request => request.Target, PrepareRenameAccountAsync),
            AccountWrite<ChatCreditTargetRequest>(AccountsCapability.Credit, AccountsCapability.Operations.UpdateUtilizationTarget,
                AIFunctionFactory.Create(UpdateCreditTargetSchema, "UpdateCreditUtilizationTarget"), request => request.Target, PrepareCreditTargetAsync)
        ];
    }

    private AgentTool AccountWrite<T>(string subArea, string operation, AIFunction schema, Func<T, ChatAccountTarget> target,
        Func<T, CancellationToken, Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?>> prepare)
        where T : class
    {
        return new AgentTool(subArea, operation, AgentPermissionKind.Write, schema,
            new AgentToolPermissionRequirement(AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read))
        {
            WriteContract = new AgentWriteContract(AgentMutationKind.Update,
                async (arguments, ct) => Read<T>(arguments) is { } request ? (await prepare(request, ct))?.Plan : null,
                async (arguments, token, ct) =>
                {
                    if (Read<T>(arguments) is not { } request || BankDatabase(target(request)?.Provider) is not { } database)
                    {
                        return false;
                    }

                    await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    if (await prepare(request, ct) is not { } approved || approved.Plan.StateToken != token || !await approved.Commit(ct))
                    {
                        return false;
                    }

                    await transaction.CommitAsync(ct);
                    return true;
                })
        };
    }

    private async Task<ZInAccount?> LoadAccountAsync(ChatAccountTarget? target, CancellationToken ct)
    {
        var provider = FinancialProviders.Resolve(target?.Provider?.Trim());
        if (provider is null || target?.AccountSuffix is not { Length: 4 } suffix)
        {
            return null;
        }

        var accounts = (await _service.GetAccountsAsync(provider.Key, ct))
            .Where(account => FinancialProviders.Resolve(account.Provider)?.Key == provider.Key &&
                string.Equals(AccountSuffix(account.AccountNumber), suffix, StringComparison.OrdinalIgnoreCase))
            .Take(2).ToArray();
        return accounts.Length == 1 ? accounts[0] : null;
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareRenameAccountAsync(
        ChatRenameAccountRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100 ||
            await LoadAccountAsync(request.Target, ct) is not { } account)
        {
            return null;
        }

        var name = request.Name.Trim();
        if (name == account.Name || name.Contains(account.AccountNumber, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var plan = new AgentWritePlan(AccountLabel(account),
            [$"Display name: {SafeAccountName(account)} → {name}.", "Provider, account type, balances and statements do not change."],
            Fingerprint(new { account.Provider, account.AccountNumber, account.Name, account.Kind, NewName = name }));
        return (plan, async token =>
        {
            var saved = await _service.UpdateAccountAsync(account.Provider, account.AccountNumber, new(name), token);
            return saved.AccountNumber == account.AccountNumber && saved.Name == name;
        });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<bool>> Commit)?> PrepareCreditTargetAsync(
        ChatCreditTargetRequest request, CancellationToken ct)
    {
        if (request.TargetPercent is <= 0m or > 100m || decimal.Round(request.TargetPercent, 2) != request.TargetPercent ||
            await LoadAccountAsync(request.Target, ct) is not { Kind: ZInAccountKind.Credit } account)
        {
            return null;
        }

        var current = await _service.GetCreditUtilizationAsync(account.Provider, account.AccountNumber, ct);
        if (current.TargetPercent == request.TargetPercent)
        {
            return null;
        }

        var previous = current.TargetPercent is decimal prior ? Percent(prior) : "not set";
        var plan = new AgentWritePlan(AccountLabel(account),
            [$"Credit utilization target: {previous} → {Percent(request.TargetPercent)}.",
             "This changes an analytical target only. It does not change the bank credit limit or balance."],
            Fingerprint(new { account.Provider, account.AccountNumber, account.Kind, current.TargetPercent, NewTarget = request.TargetPercent }));
        return (plan, async token => (await _service.SetCreditUtilizationTargetAsync(account.Provider, account.AccountNumber,
            new UpdateZInUtilizationTargetRequest(request.TargetPercent), token)).TargetPercent == request.TargetPercent);
    }

    private static string AccountSuffix(string accountNumber) => accountNumber.Length > 4 ? accountNumber[^4..] : "[masked]";
    private static string SafeAccountName(ZInAccount account) => string.IsNullOrEmpty(account.AccountNumber)
        ? account.Name : account.Name.Replace(account.AccountNumber, "[masked]", StringComparison.OrdinalIgnoreCase);
    private static string AccountLabel(ZInAccount account) => $"{account.Provider} account ending {AccountSuffix(account.AccountNumber)}";
    private static string Percent(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture) + "%";

    [Description("Propose renaming one exact owned imported account. Identify it using the provider and the last four characters from the account portfolio. Do not change banking configuration.")]
    private static string RenameAccountSchema(ChatRenameAccountRequest request) => throw DirectInvocation();

    [Description("Propose setting a credit account's analytical utilization target above 0% and at most 100%. Use the provider and last four characters from the portfolio; this does not change the credit limit.")]
    private static string UpdateCreditTargetSchema(ChatCreditTargetRequest request) => throw DirectInvocation();

    private AgentTool Value(string key, string function, string field, Func<ZInTransaction, string> current,
        Func<string, int, string, CancellationToken, Task<bool>> change)
    {
        string Schema(TransactionChatValueEdit request) => throw DirectInvocation();
        return Write<TransactionChatValueEdit>(TransactionsCapability.Activity, key, AgentMutationKind.Update,
            AIFunctionFactory.Create((Func<TransactionChatValueEdit, string>)Schema, new AIFunctionFactoryOptions
            {
                Name = function,
                Description = $"Propose changing the {field.ToLowerInvariant()} of one exact owned transaction. Do not change matching or future records."
            }),
            request => request.Target,
            (scope, request) => !Ordinary(scope.Record) || !Text(request.Value) || current(scope.Record) == request.Value.Trim()
                ? null : [$"{field}: {current(scope.Record)} → {request.Value.Trim()}", "Only this transaction changes."],
            (scope, request, ct) => change(scope.Provider, scope.Record.Id, request.Value.Trim(), ct));
    }

    private AgentTool Clear(string key, string function, string field, Func<ZInTransaction, string?> current,
        Func<ZInTransaction, string> original, Func<string, int, CancellationToken, Task<bool>> change)
    {
        string Schema(TransactionChatTarget request) => throw DirectInvocation();
        return Write<TransactionChatTarget>(TransactionsCapability.Activity, key, AgentMutationKind.Update,
            AIFunctionFactory.Create((Func<TransactionChatTarget, string>)Schema, new AIFunctionFactoryOptions
            {
                Name = function,
                Description = $"Propose clearing the {field.ToLowerInvariant()} override on one exact owned transaction."
            }),
            request => request,
            (scope, _) => !Ordinary(scope.Record) || string.IsNullOrWhiteSpace(current(scope.Record))
                ? null : [$"{field}: {current(scope.Record)} → {original(scope.Record)}", "Restore the original value on only this transaction."],
            (scope, _, ct) => change(scope.Provider, scope.Record.Id, ct));
    }

    private AgentTool Write<T>(string subArea, string key, AgentMutationKind kind, AIFunction schema,
        Func<T, TransactionChatTarget> target, Func<TransactionScopeSnapshot, T, IReadOnlyList<string>?> changes,
        Func<TransactionScopeSnapshot, T, CancellationToken, Task<bool>> commit) where T : class
    {
        return new AgentTool(subArea, key, AgentPermissionKind.Write, schema,
            new AgentToolPermissionRequirement(TransactionsCapability.Activity,
                TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read))
        {
            WriteContract = new AgentWriteContract(kind,
                async (arguments, ct) =>
                {
                    var request = Read<T>(arguments);
                    if (request is null || await LoadAsync(target(request), ct) is not { } scope ||
                        changes(scope, request) is not { } proposed)
                    {
                        return null;
                    }

                    return new AgentWritePlan(TargetLabel(scope), proposed, Stamp(scope));
                },
                async (arguments, token, ct) =>
                {
                    var request = Read<T>(arguments);
                    var selected = request is null ? null : target(request);
                    var provider = FinancialProviders.Resolve(selected?.Provider);
                    if (request is null || selected is null || provider is null)
                    {
                        return false;
                    }

                    var database = provider.Key == FinancialProviders.CapitecKey ? _capitec.Database : _discovery.Database;
                    await using var transaction = await database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    if (await LoadAsync(selected, ct) is not { } scope || changes(scope, request) is null ||
                        token != Stamp(scope) || !await commit(scope, request, ct))
                    {
                        return false;
                    }

                    await transaction.CommitAsync(ct);
                    return true;
                })
        };
    }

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

    private static IReadOnlyList<string>? PrepareCreateSplit(TransactionScopeSnapshot scope, TransactionChatSplitRequest request)
    {
        if (!Ordinary(scope.Record) || request.Children is null || request.Children.Count is < 2 or > 8 ||
            request.Children.Any(child => child is null || !Text(child.Description) ||
                !Text(child.Category) || !Money(child.Amount)) || request.Children.Sum(child => child.Amount) != Amount(scope.Record))
        {
            return null;
        }

        return request.Children.Select(child => $"{child.Description.Trim()} · {Rand(child.Amount)} · {child.Category.Trim()}")
            .Prepend("Replace the imported transaction’s reportable allocation with these split parts. The original transaction is kept.").ToArray();
    }

    private static IReadOnlyList<string>? PrepareUpdateSplit(TransactionScopeSnapshot scope, TransactionChatSplitEdit request)
    {
        if (scope.Record.ParentTransactionId is not int parentId || request.Changes is not { } edit ||
            !Text(edit.Description) || !Text(edit.Category) || !Money(edit.Amount))
        {
            return null;
        }

        var parent = scope.Family.SingleOrDefault(record => record.Id == parentId && record.IsSplitParent);
        var siblingTotal = scope.Family.Where(record => record.ParentTransactionId == parentId && record.Id != scope.Record.Id)
            .Sum(Amount);
        if (parent is null || siblingTotal + edit.Amount != Amount(parent))
        {
            return null;
        }

        return [
            $"Description: {scope.Record.Description} → {edit.Description.Trim()}",
            $"Amount: {Rand(Amount(scope.Record))} → {Rand(edit.Amount)}",
            $"Category: {scope.Record.Category} → {edit.Category.Trim()}",
            "Other split parts and the imported record are unchanged."
        ];
    }

    private static IReadOnlyList<string>? PrepareRevertSplit(TransactionScopeSnapshot scope, TransactionChatTarget _)
    {
        var children = scope.Family.Where(item => item.ParentTransactionId == scope.Record.Id).ToArray();
        if (!scope.Record.IsSplitParent || scope.Record.ParentTransactionId is not null || children.Length is < 2 or > 8)
        {
            return null;
        }

        return children.Select(child => $"Remove part #{child.Id}: {child.Description} · {Rand(Amount(child))} · {child.Category}")
            .Prepend("Remove these split parts and restore the original imported record to reporting.").ToArray();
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
    private static bool Money(decimal amount) => amount > 0 && amount <= 999_999_999m && decimal.Round(amount, 2) == amount;
    private static decimal Amount(ZInTransaction transaction) => Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m);
    private static string Rand(decimal amount) => "R" + amount.ToString("N2", CultureInfo.InvariantCulture);
    private static string TargetLabel(TransactionScopeSnapshot scope) =>
        $"{scope.Provider} transaction #{scope.Record.Id} · {scope.Record.Date:yyyy-MM-dd} · {Rand(Amount(scope.Record))}";
    private static string Stamp(TransactionScopeSnapshot scope) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(scope, JsonSerializerOptions.Web)));

    [Description("Propose splitting one exact imported transaction. All explicitly requested parts must sum to the original amount.")]
    private static string CreateSplitSchema(TransactionChatSplitRequest request) => throw DirectInvocation();

    [Description("Propose editing one exact split child. Preserve the parent amount and all other split parts.")]
    private static string UpdateSplitSchema(TransactionChatSplitEdit request) => throw DirectInvocation();

    [Description("Propose removing the split parts from one exact imported parent transaction. Does not delete the bank record.")]
    private static string RevertSplitSchema(TransactionChatTarget request) => throw DirectInvocation();

    private static InvalidOperationException DirectInvocation() =>
        new("Transaction writes must use the server-controlled approval contract.");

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

}
