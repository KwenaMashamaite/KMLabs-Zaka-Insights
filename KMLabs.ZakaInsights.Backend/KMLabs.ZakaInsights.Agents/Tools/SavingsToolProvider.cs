using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes savings accounts, movements, contributions, goals, and targets.</summary>
public sealed class SavingsToolProvider : IAgentToolProvider
{
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web);

    private readonly ISavingsService _service;

    /// <summary>Initializes a new instance of the <see cref="SavingsToolProvider"/> class.</summary>
    /// <param name="service">The savings service for the signed-in user.</param>
    public SavingsToolProvider(ISavingsService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => SavingsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(SavingsCapability.Accounts, SavingsCapability.Operations.AccountsList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetSavingsAccountsAsync), new AgentToolPermissionRequirement(AccountsCapability.Key, AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Movement, SavingsCapability.Operations.MovementContributions, AgentPermissionKind.Read, AIFunctionFactory.Create(GetContributionsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Movement, SavingsCapability.Operations.MovementTransactions, AgentPermissionKind.Read, AIFunctionFactory.Create(GetAccountMovementsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetGoalsAsync)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsHistory, AgentPermissionKind.Read, AIFunctionFactory.Create(GetGoalsAsOfAsync), new AgentToolPermissionRequirement(SavingsCapability.Key, SavingsCapability.Goals, SavingsCapability.Operations.GoalsView, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsTargets, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTargetsAsync)),
            Write<ChatCreateSavingsGoalRequest>(SavingsCapability.Operations.CreateGoal, AgentMutationKind.Create, AIFunctionFactory.Create(CreateGoalSchema), PrepareCreateGoalAsync),
            Write<ChatUpdateSavingsGoalRequest>(SavingsCapability.Operations.UpdateGoal, AgentMutationKind.Update, AIFunctionFactory.Create(UpdateGoalSchema), PrepareUpdateGoalAsync),
            Write<ChatCreateSavingsTargetRequest>(SavingsCapability.Operations.CreateTarget, AgentMutationKind.Create, AIFunctionFactory.Create(CreateTargetSchema), PrepareCreateTargetAsync),
            Write<ChatUpdateSavingsTargetRequest>(SavingsCapability.Operations.UpdateTarget, AgentMutationKind.Update, AIFunctionFactory.Create(UpdateTargetSchema), PrepareUpdateTargetAsync),
            Write<int>(SavingsCapability.Operations.DeleteTarget, AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteTargetSchema), PrepareDeleteTargetAsync, "targetId"),
            Write<ChatSavingsAllocationRequest>(SavingsCapability.Operations.CommitAllocation, AgentMutationKind.Update, AIFunctionFactory.Create(CommitAllocationSchema), PrepareAllocationAsync)
        ];
    }

    [Description("Gets accounts marked as savings accounts, including provider, account, and balance information.")]
    private async Task<string> GetSavingsAccountsAsync(CancellationToken cancellationToken = default)
    {
        var accounts = await _service.GetSavingsAccountsAsync(cancellationToken);
        return JsonSerializer.Serialize(accounts.Select(account => new
        {
            account.Provider,
            AccountSuffix = Suffix(account.AccountNumber),
            account.AccountType,
            account.CurrentBalance
        }));
    }

    [Description("Gets imported money-in transactions recorded as savings contributions.")]
    private async Task<string> GetContributionsAsync(CancellationToken cancellationToken = default)
    {
        var contributions = await _service.GetContributionsAsync(cancellationToken);
        return JsonSerializer.Serialize(contributions.Select(item => new { AccountSuffix = Suffix(item.AccountNumber), item.Date, item.Amount }));
    }

    [Description("Gets imported credits, debits, and fees that changed savings-account balances.")]
    private async Task<string> GetAccountMovementsAsync(CancellationToken cancellationToken = default)
    {
        var movements = await _service.GetAccountMovementsAsync(cancellationToken);
        return JsonSerializer.Serialize(movements.Select(item => new
        {
            AccountSuffix = Suffix(item.AccountNumber), item.Date, item.MoneyIn, item.MoneyOut, item.Fee, item.Balance, item.NetAmount
        }));
    }

    [Description("Gets all savings goals with balances, allocations, progress, dates, status, and targets.")]
    private async Task<string> GetGoalsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize((await _service.GetGoalsAsync(cancellationToken)).Select(SafeGoal));
    }

    [Description("Gets savings goals and allocations as they stood on a specified date.")]
    private async Task<string> GetGoalsAsOfAsync(
        [Description("The inclusive historical date for goal balances.")] DateTime asOfDate,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize((await _service.GetGoalsAsOfAsync(asOfDate, cancellationToken)).Select(SafeGoal));
    }

    [Description("Gets all savings targets with amounts, progress, dates, and related goal information.")]
    private async Task<string> GetTargetsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize((await _service.GetTargetsAsync(cancellationToken)).Select(SafeTarget));
    }

    private AgentTool Write<T>(string operation, AgentMutationKind kind, AIFunction schema,
        Func<T, CancellationToken, Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?>> prepare,
        string argumentKey = "request")
    {
        async Task<AgentWriteCompletion> CommitAsync(AIFunctionArguments arguments, string stateToken, CancellationToken ct)
        {
            if (!TryRead<T>(arguments, argumentKey, out var input))
            {
                return new(false);
            }

            return await _service.InWriteTransactionAsync(async token =>
            {
                var current = await prepare(input!, token);
                return current is { } approved && approved.Plan.StateToken == stateToken
                    ? await approved.Commit(token) : new AgentWriteCompletion(false);
            }, result => result.Applied, ct);
        }

        return new AgentTool(SavingsCapability.Goals, operation, AgentPermissionKind.Write, schema)
        {
            WriteContract = new AgentWriteContract(kind,
                async (arguments, ct) => TryRead<T>(arguments, argumentKey, out var input)
                    ? (await prepare(input!, ct))?.Plan : null,
                async (arguments, token, ct) => (await CommitAsync(arguments, token, ct)).Applied,
                CommitWithRecordAsync: CommitAsync)
        };
    }

    private static AgentWriteCompletion GoalCompletion(SavingsGoal goal, int? expectedId = null) =>
        goal.Id > 0 && (expectedId is null || goal.Id == expectedId)
            ? new(true, new(FinancialChatRecordKind.SavingsGoal, goal.Id)) : new(false);

    private static AgentWriteCompletion TargetCompletion(SavingsTarget target, int parentId, int? expectedId = null) =>
        target.Id > 0 && target.GoalId == parentId && (expectedId is null || target.Id == expectedId)
            ? new(true, new(FinancialChatRecordKind.SavingsTarget, target.Id, parentId)) : new(false);

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareCreateGoalAsync(
        ChatCreateSavingsGoalRequest request, CancellationToken ct)
    {
        if (!ValidName(request.Name) || !ValidAmount(request.TargetAmount) ||
            !TryGoalPeriod(request.StartDate, request.TargetDate, out var start, out var end) ||
            string.IsNullOrWhiteSpace(request.Provider) || request.AccountSuffix is not { Length: 4 })
        {
            return null;
        }

        var accounts = await _service.GetSavingsAccountsAsync(ct);
        var matches = accounts.Where(account => string.Equals(account.Provider, request.Provider.Trim(), StringComparison.OrdinalIgnoreCase) &&
            Suffix(account.AccountNumber) == request.AccountSuffix).Take(2).ToArray();
        if (matches.Length != 1)
        {
            return null;
        }

        var account = matches[0];
        var goals = (await _service.GetGoalsForApprovalAsync(ct))
            .Where(goal => goal.AccountNumber == account.AccountNumber).OrderBy(goal => goal.Id).ToArray();
        if (goals.Any(goal => Active(goal) && goal.StartDate <= end && goal.TargetDate >= start))
        {
            return null;
        }

        var draft = new CreateSavingsGoalRequest(account.AccountNumber, request.Name.Trim(), request.TargetAmount, start, end);
        var preview = new AgentWritePlan(draft.Name,
            [$"Create goal for {account.Provider} savings account ending {request.AccountSuffix}.",
             $"Goal: {draft.Name}, {Rand(draft.TargetAmount)}, {Month(start)} to {Month(end)}.", "No funds are moved."],
            Fingerprint(new { Account = account, Goals = goals, Request = draft }));
        return (preview, async token => GoalCompletion(await _service.CreateGoalAsync(draft, token)));
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareUpdateGoalAsync(
        ChatUpdateSavingsGoalRequest request, CancellationToken ct)
    {
        if (!ValidName(request.Name) || !ValidAmount(request.TargetAmount) ||
            !TryGoalPeriod(request.StartDate, request.TargetDate, out var start, out var end))
        {
            return null;
        }

        var all = await _service.GetGoalsForApprovalAsync(ct);
        var goal = all.SingleOrDefault(item => item.Id == request.GoalId && Active(item));
        if (goal is null || request.TargetAmount < goal.SavedAmount ||
            request.TargetAmount < goal.Targets.Sum(target => target.TargetAmount))
        {
            return null;
        }

        var others = all.Where(item => item.Id != goal.Id && item.AccountNumber == goal.AccountNumber)
            .OrderBy(item => item.Id).ToArray();
        if (others.Any(item => Active(item) && item.StartDate <= end && item.TargetDate >= start))
        {
            return null;
        }

        var draft = new UpdateSavingsGoalRequest(request.Name.Trim(), request.TargetAmount, start, end);
        var preview = new AgentWritePlan(GoalLabel(goal),
            [$"Name: {goal.Name} → {draft.Name}.", $"Goal amount: {Rand(goal.TargetAmount)} → {Rand(draft.TargetAmount)}.",
             $"Months: {Month(goal.StartDate)}–{Month(goal.TargetDate)} → {Month(start)}–{Month(end)}.", "No funds are moved."],
            Fingerprint(new { Goal = goal, Others = others, Request = draft }));
        return (preview, async token => GoalCompletion(await _service.UpdateGoalAsync(goal.Id, draft, token), goal.Id));
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareCreateTargetAsync(
        ChatCreateSavingsTargetRequest request, CancellationToken ct)
    {
        var goal = (await _service.GetGoalsForApprovalAsync(ct)).SingleOrDefault(item => item.Id == request.GoalId && Active(item));
        if (goal is null || !TryTarget(goal, null, request.Name, request.TargetAmount, request.TargetDate, out var date))
        {
            return null;
        }

        var draft = new CreateSavingsTargetRequest(goal.AccountNumber, goal.Id, request.Name.Trim(), request.TargetAmount, date);
        var preview = new AgentWritePlan(GoalLabel(goal),
            [$"Add one target: {draft.Name}, {Rand(draft.TargetAmount)}, {Month(date)}.", "No funds are moved."],
            Fingerprint(new { Goal = goal, Request = draft }));
        return (preview, async token => TargetCompletion(await _service.CreateTargetAsync(draft, token), goal.Id));
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareUpdateTargetAsync(
        ChatUpdateSavingsTargetRequest request, CancellationToken ct)
    {
        var goal = (await _service.GetGoalsForApprovalAsync(ct)).SingleOrDefault(item => Active(item) && item.Targets.Any(target => target.Id == request.TargetId));
        if (goal?.Targets.SingleOrDefault(target => target.Id == request.TargetId) is not { } target ||
            request.TargetAmount < target.SavedAmount ||
            !TryTarget(goal, target.Id, request.Name, request.TargetAmount, request.TargetDate, out var date))
        {
            return null;
        }

        var draft = new UpdateSavingsTargetRequest(goal.AccountNumber, request.Name.Trim(), request.TargetAmount, date);
        var preview = new AgentWritePlan(TargetLabel(target),
            [$"Goal: {GoalLabel(goal)}.", $"Name: {target.Name} → {draft.Name}.",
             $"Amount: {Rand(target.TargetAmount)} → {Rand(draft.TargetAmount)}.",
             $"Month: {Month(target.TargetDate)} → {Month(date)}.", "No funds are moved."],
            Fingerprint(new { Goal = goal, Target = target, Request = draft }));
        return (preview, async token => TargetCompletion(await _service.UpdateTargetAsync(target.Id, draft, token), goal.Id, target.Id));
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareDeleteTargetAsync(
        int id, CancellationToken ct)
    {
        var goal = (await _service.GetGoalsForApprovalAsync(ct)).SingleOrDefault(item => Active(item) && item.Targets.Any(target => target.Id == id));
        if (goal?.Targets.SingleOrDefault(target => target.Id == id) is not { } target)
        {
            return null;
        }

        var preview = new AgentWritePlan(TargetLabel(target),
            [$"Remove the {Month(target.TargetDate)} target from {GoalLabel(goal)}.",
             $"Target amount: {Rand(target.TargetAmount)}. Allocated to this target: {Rand(target.SavedAmount)}.",
             "The target and its allocation lines are removed; this does not move any funds."],
            Fingerprint(new { Goal = goal, Target = target }));
        return (preview, async token =>
        {
            await _service.DeleteTargetAsync(id, token);
            return new AgentWriteCompletion(true);
        });
    }

    private async Task<(AgentWritePlan Plan, Func<CancellationToken, Task<AgentWriteCompletion>> Commit)?> PrepareAllocationAsync(
        ChatSavingsAllocationRequest request, CancellationToken ct)
    {
        if (!ValidAmount(request.Amount))
        {
            return null;
        }

        var goal = (await _service.GetGoalsForApprovalAsync(ct)).SingleOrDefault(item => item.Id == request.GoalId && Active(item));
        if (goal?.Targets.SingleOrDefault(target => target.Id == request.TargetId) is not { } target ||
            request.Amount > goal.AllocationBudget ||
            request.Amount > target.TargetAmount - target.SavedAmount)
        {
            return null;
        }

        var preview = new AgentWritePlan(TargetLabel(target),
            [$"Allocate {Rand(request.Amount)} to {TargetLabel(target)} under {GoalLabel(goal)}.",
             $"Target progress: {Rand(target.SavedAmount)} → {Rand(target.SavedAmount + request.Amount)}.",
             $"Unallocated amount: {Rand(goal.AllocationBudget)} → {Rand(goal.AllocationBudget - request.Amount)}.",
             "Manual bookkeeping only. No bank funds move, and automatic allocation settings do not change."],
            Fingerprint(new { Goal = goal, Target = target, Request = request }));
        var draft = new SavingsTargetAllocation(target.Id, request.Amount);
        return (preview, async token =>
        {
            var saved = await _service.CommitApprovedAllocationAsync(goal.Id, draft, token);
            var updated = saved.Targets.SingleOrDefault(item => item.Id == target.Id);
            return saved.Id == goal.Id && updated is not null && updated.SavedAmount == target.SavedAmount + request.Amount
                ? TargetCompletion(updated, goal.Id, target.Id) : new AgentWriteCompletion(false);
        });
    }

    private static bool TryRead<T>(AIFunctionArguments arguments, string key, out T? request)
    {
        request = default;
        if (!arguments.TryGetValue(key, out var input) || input is null)
        {
            return false;
        }

        try
        {
            var json = input is JsonElement element ? element : JsonSerializer.SerializeToElement(input, InputOptions);
            request = json.Deserialize<T>(InputOptions);
            return request is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryGoalPeriod(DateTime first, DateTime last, out DateTime start, out DateTime end)
    {
        start = new DateTime(first.Year, first.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        end = new DateTime(last.Year, last.Month, DateTime.DaysInMonth(last.Year, last.Month), 0, 0, 0, DateTimeKind.Utc);
        var today = DateTime.UtcNow.Date;
        return start.Year == today.Year && end.Year == today.Year && start >= today && end >= start;
    }

    private static bool TryTarget(SavingsGoal goal, int? targetId, string? name, decimal amount, DateTime requestDate, out DateTime date)
    {
        var year = goal.TargetDate.Year;
        date = new DateTime(year, requestDate.Month, DateTime.DaysInMonth(year, requestDate.Month), 0, 0, 0, DateTimeKind.Utc);
        var others = goal.Targets.Where(target => target.Id != targetId).ToArray();
        var candidate = date;
        return ValidName(name) && ValidAmount(amount) && requestDate.Year == year && date >= DateTime.UtcNow.Date &&
            date >= goal.StartDate.Date && date <= goal.TargetDate.Date &&
            others.All(target => target.TargetDate.Date != candidate) &&
            others.Sum(target => target.TargetAmount) + amount <= goal.TargetAmount;
    }

    private static object SafeGoal(SavingsGoal goal) => new
    {
        goal.Id, AccountSuffix = Suffix(goal.AccountNumber), goal.Name, goal.Status, goal.TargetAmount,
        goal.SavedAmount, goal.OpeningBalance, goal.ClosingBalance, goal.AllocationBudget, goal.AutoCommitAllocations,
        goal.CreatedAtUtc, goal.CompletedAtUtc, goal.StartDate, goal.TargetDate, Targets = goal.Targets.Select(SafeTarget)
    };

    private static object SafeTarget(SavingsTarget target) => new
    {
        target.Id, target.GoalId, AccountSuffix = Suffix(target.AccountNumber), target.Name,
        target.TargetAmount, target.SavedAmount, target.CreatedAtUtc, target.TargetDate
    };

    private static string Suffix(string accountNumber) => accountNumber.Length > 4 ? accountNumber[^4..] : "[masked]";
    private static bool Active(SavingsGoal goal) => goal.TargetDate.Date >= DateTime.UtcNow.Date &&
        string.Equals(goal.Status, "In progress", StringComparison.Ordinal);
    private static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 120;
    private static bool ValidAmount(decimal amount) => amount is > 0 and <= 9_999_999_999_999_999.99m && decimal.Round(amount, 2) == amount;
    private static string GoalLabel(SavingsGoal goal) => $"{goal.Name} (#{goal.Id})";
    private static string TargetLabel(SavingsTarget target) => $"{target.Name} (#{target.Id})";
    private static string Month(DateTime date) => date.ToString("MMM yyyy", CultureInfo.InvariantCulture);
    private static string Rand(decimal amount) => "R" + amount.ToString("N2", CultureInfo.InvariantCulture);
    private static string Fingerprint(object value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, InputOptions)));

    [Description("Propose one new savings goal, using the provider and last four digits from the savings account list. Ask if ambiguous; never request the full account number.")]
    private static string CreateGoalSchema(ChatCreateSavingsGoalRequest request) => throw DirectInvocation();

    [Description("Propose editing one active owned goal by exact goal ID, name, amount and dates. Does not close a goal.")]
    private static string UpdateGoalSchema(ChatUpdateSavingsGoalRequest request) => throw DirectInvocation();

    [Description("Propose one new target under an exact active owned goal, with name, amount and month. Does not repeat across months.")]
    private static string CreateTargetSchema(ChatCreateSavingsTargetRequest request) => throw DirectInvocation();

    [Description("Propose editing one target's name, amount and month by exact target ID. Does not move the target to a different goal.")]
    private static string UpdateTargetSchema(ChatUpdateSavingsTargetRequest request) => throw DirectInvocation();

    [Description("Propose deleting one owned target by exact target ID, including its allocation lines. Manual confirmation is required.")]
    private static string DeleteTargetSchema(int targetId) => throw DirectInvocation();

    [Description("Propose assigning an exact amount to one target under an exact goal ID. Requires manual approval and does not move bank funds or change automatic allocations.")]
    private static string CommitAllocationSchema(ChatSavingsAllocationRequest request) => throw DirectInvocation();

    private static InvalidOperationException DirectInvocation() =>
        new("Savings writes must use the Financial Chat approval flow.");
}
