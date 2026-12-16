using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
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

/// <summary>Exposes imported accounts, display names, and credit utilization.</summary>
public sealed class AccountsToolProvider : IAgentToolProvider
{
    private readonly IFinancialDataService _service;
    private readonly CapitecBankDbContext _capitec;
    private readonly DiscoveryBankDbContext _discovery;

    /// <summary>Initializes a new instance of the <see cref="AccountsToolProvider"/> class.</summary>
    /// <param name="service">The financial data service for the signed-in user.</param>
    /// <param name="capitec">The scoped Capitec database.</param>
    /// <param name="discovery">The scoped Discovery database.</param>
    public AccountsToolProvider(IFinancialDataService service, CapitecBankDbContext capitec,
        DiscoveryBankDbContext discovery)
    {
        _service = service;
        _capitec = capitec;
        _discovery = discovery;
    }

    /// <inheritdoc />
    public string CapabilityKey => AccountsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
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

    private DbContext? BankDatabase(string? value)
    {
        return FinancialProviders.Resolve(value)?.Key switch
        {
            FinancialProviders.CapitecKey => _capitec,
            FinancialProviders.DiscoveryKey => _discovery,
            _ => null
        };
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

    private static string Fingerprint<T>(T state) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state, JsonSerializerOptions.Web)));

    private static InvalidOperationException DirectInvocation() =>
        new("Transaction writes must use the server-controlled approval contract.");
}
