using System.Globalization;
using System.Security.Cryptography;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes budget plans, progress, periods, and supporting transactions.</summary>
public sealed class BudgetToolProvider : IAgentToolProvider
{
    private readonly IBudgetService _service;
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web);
    private readonly IBudgetWriteSnapshotReader _snapshots;

    /// <summary>Initializes a new instance of the <see cref="BudgetToolProvider"/> class.</summary>
    /// <param name="service">The budget service for the signed-in user.</param>
    /// <param name="snapshots">The mutation-free approval snapshots.</param>
    public BudgetToolProvider(IBudgetService service, IBudgetWriteSnapshotReader snapshots)
    {
        _service = service;
        _snapshots = snapshots;
    }

    /// <inheritdoc />
    public string CapabilityKey => BudgetsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(BudgetsCapability.Periods, BudgetsCapability.Operations.PeriodsView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetsAsync)),
            new AgentTool(BudgetsCapability.Items, BudgetsCapability.Operations.ItemsView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetItemsAsync)),
            new AgentTool(BudgetsCapability.Periods, BudgetsCapability.Operations.PeriodsList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetPeriodsAsync)),
            new AgentTool(BudgetsCapability.Items, BudgetsCapability.Operations.ItemsCompare, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetItemSpendSummariesAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read)),
            new AgentTool(BudgetsCapability.Periods, BudgetsCapability.Operations.PeriodsIncome, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetPeriodProposalAsync), new AgentToolPermissionRequirement(SalaryCapability.Key, SalaryCapability.Payslips, SalaryCapability.Operations.PayslipsList, AgentPermissionKind.Read), new AgentToolPermissionRequirement(SalaryCapability.Key, SalaryCapability.Payslips, SalaryCapability.Operations.PayslipsView, AgentPermissionKind.Read)),
            new AgentTool(BudgetsCapability.Items, BudgetsCapability.Operations.ItemsTransactions, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetItemTransactionsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read)),
            Write<BudgetChatPeriodRequest>(BudgetsCapability.Periods, BudgetsCapability.Operations.CreateBudget,
                AgentMutationKind.Create, AIFunctionFactory.Create(CreatePeriodSchema, "CreateBudgetPeriod"),
                PrepareCreatePeriodAsync, CreatePeriodAsync, serialize: false),
            Write<BudgetChatPeriodEditRequest>(BudgetsCapability.Periods, BudgetsCapability.Operations.UpdateBudget,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdatePeriodSchema, "UpdateBudgetPeriod"),
                PrepareUpdatePeriodAsync, UpdatePeriodAsync),
            Write<CreateBudgetItemRequest>(BudgetsCapability.Items, BudgetsCapability.Operations.CreateItem,
                AgentMutationKind.Create, AIFunctionFactory.Create(CreateItemSchema, "CreateBudgetItem"),
                PrepareCreateItemAsync, async (request, ct) => BudgetItemCompletion(await _service.CreateBudgetItemAsync(request, ct))),
            Write<BudgetChatItemEditRequest>(BudgetsCapability.Items, BudgetsCapability.Operations.UpdateItem,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdateItemSchema, "UpdateBudgetItem"),
                PrepareUpdateItemAsync, UpdateItemAsync),
            Write<int>(BudgetsCapability.Items, BudgetsCapability.Operations.DeleteItem,
                AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteItemSchema, "DeleteBudgetItem"),
                PrepareDeleteItemAsync, DeleteItemAsync, argumentKey: "itemId")
        ];
    }

    [Description("Gets all budget periods with income, allocated amounts, remaining amounts, dates, and finalization state.")]
    private async Task<string> GetBudgetsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetsAsync(cancellationToken));
    }

    [Description("Gets every budget item with its identifier, customer-facing name, category, limit, current spend, remaining amount, progress, matching rules, and owning budget. Supply a month to inspect one budget period; omit it to inspect all available periods. Resolve the user's wording from the returned names and categories.")]
    private async Task<string> GetBudgetItemsAsync(
        [Description("Optional date within the budget month.")] DateTime? budgetMonth = null,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(
            await _service.GetBudgetItemsAsync(budgetMonth, null, cancellationToken));
    }

    [Description("Gets the available budget-period identifiers and dates.")]
    private async Task<string> GetBudgetPeriodsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetPeriodsAsync(cancellationToken));
    }

    [Description("Gets every budget item's identifier, actual name, category, target, and spend across an inclusive budget-month range. Use this complete result to resolve the requested item and compare any number of periods.")]
    private async Task<string> GetBudgetItemSpendSummariesAsync(
        [Description("A date within the first budget month.")] DateTime fromBudgetMonth,
        [Description("A date within the final budget month.")] DateTime toBudgetMonth,
        CancellationToken cancellationToken = default)
    {
        var summaries = await _service.GetBudgetItemSpendSummariesAsync(
            fromBudgetMonth,
            toBudgetMonth,
            cancellationToken);
        return JsonSerializer.Serialize(summaries);
    }

    [Description("Gets the payslip-backed income proposal available for a new budget month.")]
    private async Task<string> GetBudgetPeriodProposalAsync(
        [Description("A date within the proposed budget month.")] DateTime budgetMonth,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetPeriodProposalAsync(budgetMonth, cancellationToken));
    }

    [Description("Gets the imported transactions contributing to one budget item's spending total.")]
    private async Task<string> GetBudgetItemTransactionsAsync(
        [Description("The budget item identifier returned by the budget items tool.")] int budgetItemId,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetItemTransactionsAsync(budgetItemId, cancellationToken));
    }

    private AgentTool Write<T>(string subArea, string operation, AgentMutationKind kind,
        AIFunction schema, Func<T, CancellationToken, Task<AgentWritePlan?>> prepare,
        Func<T, CancellationToken, Task<AgentWriteCompletion>> change, bool serialize = true, string argumentKey = "request")
    {
        async Task<AgentWriteCompletion> CommitAsync(AIFunctionArguments arguments, string stateToken, CancellationToken ct)
        {
            if (!TryRead<T>(arguments, argumentKey, out var selected))
            {
                return new(false);
            }

            async Task<AgentWriteCompletion> ApplyAsync(CancellationToken token)
            {
                var current = await prepare(selected!, token);
                return current is not null && current.StateToken == stateToken ? await change(selected!, token) : new(false);
            }

            // Creating a period already owns its write transaction in BudgetService.
            return serialize ? await _service.InWriteTransactionAsync(ApplyAsync, completed => completed.Applied, ct)
                : await ApplyAsync(ct);
        }

        return new AgentTool(subArea, operation, AgentPermissionKind.Write, schema)
        {
            WriteContract = new AgentWriteContract(kind,
                async (arguments, ct) => TryRead<T>(arguments, argumentKey, out var selected)
                    ? await prepare(selected!, ct) : null,
                async (arguments, token, ct) => (await CommitAsync(arguments, token, ct)).Applied,
                CommitWithRecordAsync: CommitAsync)
        };
    }

    private static AgentWriteCompletion BudgetPeriodCompletion(Budget? period) => period is { Id: > 0 }
        ? new(true, new(FinancialChatRecordKind.BudgetPeriod, period.Id, Period: DateOnly.FromDateTime(period.Month)))
        : new(false);

    private static AgentWriteCompletion BudgetItemCompletion(BudgetItem item) => item.Id > 0
        ? new(true, item.BudgetId is > 0 && item.BudgetMonth is DateTime month
            ? new(FinancialChatRecordKind.BudgetItem, item.Id, item.BudgetId, DateOnly.FromDateTime(month)) : null)
        : new(false);

    private async Task<AgentWritePlan?> PrepareCreatePeriodAsync(BudgetChatPeriodRequest request, CancellationToken ct)
    {
        if (!ValidAmount(request.Amount) || request.PayDay is < 1 or > 31 || request.Month.Year < 2000)
        {
            return null;
        }

        var month = Month(request.Month);
        var existing = await _snapshots.ReadBudgetsForApprovalAsync(ct);
        if (existing.Any(budget => Month(budget.FromMonth) <= month && Month(budget.ToMonth) >= month))
        {
            return null;
        }

        var proposal = await _service.GetBudgetPeriodProposalAsync(month, ct);
        return new AgentWritePlan(FormatMonth(month),
            [$"Create one budget period: {FormatMonth(month)}", $"Total: {Rand(request.Amount)}",
             $"Payday: {request.PayDay}", "Normal budget notifications may apply."],
            Stamp(new { month, proposal }));
    }

    private async Task<AgentWriteCompletion> CreatePeriodAsync(BudgetChatPeriodRequest request, CancellationToken ct)
    {
        var month = Month(request.Month);
        var created = await _service.CreateBudgetAsync(new(request.Amount, request.PayDay, month, month, Confirmed: true), ct);
        return BudgetPeriodCompletion(created.Count == 1 ? created[0] : null);
    }

    private async Task<AgentWritePlan?> PrepareUpdatePeriodAsync(BudgetChatPeriodEditRequest request, CancellationToken ct)
    {
        if (request.BudgetId <= 0 || (request.Amount is null && request.PayDay is null) ||
            request.PayDay is < 1 or > 31 || (request.Amount is { } amount && !ValidAmount(amount)))
        {
            return null;
        }

        var budget = await FindEditablePeriodAsync(request.BudgetId, ct);
        if (budget is null || (budget.Amount == (request.Amount ?? budget.Amount) &&
            budget.PayDay == (request.PayDay ?? budget.PayDay)))
        {
            return null;
        }

        return new AgentWritePlan($"Budget {budget.Id} · {FormatMonth(budget.Month)}",
            [$"Total: {Rand(budget.Amount)} → {Rand(request.Amount ?? budget.Amount)}",
             $"Payday: {budget.PayDay} → {request.PayDay ?? budget.PayDay}", "The budget month stays the same."],
            Stamp(PeriodStamp(budget)));
    }

    private async Task<AgentWriteCompletion> UpdatePeriodAsync(BudgetChatPeriodEditRequest request, CancellationToken ct)
    {
        var budget = await FindEditablePeriodAsync(request.BudgetId, ct);
        if (budget is null)
        {
            return new(false);
        }

        var updated = await _service.UpdateBudgetAsync(budget.Id, new(request.Amount ?? budget.Amount,
            request.PayDay ?? budget.PayDay, budget.FromMonth, budget.ToMonth), ct);
        return BudgetPeriodCompletion(updated.FirstOrDefault(item => item.Id == budget.Id));
    }

    private async Task<AgentWritePlan?> PrepareCreateItemAsync(CreateBudgetItemRequest request, CancellationToken ct)
    {
        if (request.BudgetId <= 0 || !ValidName(request.Name) || !ValidAmount(request.Amount) ||
            request.Rules is null || request.ComponentBudgetItemIds is null || request.ExcludedComponentBudgetItemIds is null ||
            request.Rules.Count > 4 || request.ComponentBudgetItemIds.Count + request.ExcludedComponentBudgetItemIds.Count > 8 ||
            request.Rules.Any(rule => rule is null) || request.FromDate > request.ToDate)
        {
            return null;
        }

        var budget = await FindEditablePeriodAsync(request.BudgetId, ct);
        if (budget is null || Month(budget.Month) != Month(request.BudgetMonth))
        {
            return null;
        }

        var available = await _snapshots.ReadBudgetItemsForApprovalAsync(budget.Month, ct);
        var componentIds = request.ComponentBudgetItemIds.Concat(request.ExcludedComponentBudgetItemIds).Distinct().ToArray();
        var components = available.Where(item => item.BudgetId == budget.Id && componentIds.Contains(item.Id)).OrderBy(item => item.Id).ToArray();
        if (components.Length != componentIds.Length)
        {
            return null;
        }

        var details = new List<string>
        {
            $"Amount: {Rand(request.Amount)}",
            $"{(request.IsRecurring ? "Recurring" : "This period only")}; {(request.IsMinimumAmount ? "minimum target" : "maximum allocation")}",
            $"Matching dates: {FormatDate(request.FromDate)} to {FormatDate(request.ToDate)}",
            $"Category ID: {request.TransactionCategoryId?.ToString(CultureInfo.InvariantCulture) ?? "none"}",
            $"Icon: {request.Icon ?? "default"}",
            "Included components: " + ListComponents(components, request.ComponentBudgetItemIds),
            "Excluded components: " + ListComponents(components, request.ExcludedComponentBudgetItemIds)
        };
        details.AddRange(request.Rules.Select(rule =>
            $"Rule: provider {rule.Provider ?? "any"}, category {rule.Category ?? "any"}, match {rule.DescriptionMatchType?.ToString() ?? "none"}, description {rule.DescriptionValue ?? "any"}, name {rule.Name ?? "any"}"));
        return new AgentWritePlan($"{request.Name.Trim()} · {FormatMonth(budget.Month)}", details,
            Stamp(new { period = PeriodStamp(budget), Components = components.Select(ItemStamp).ToArray() }));
    }

    private async Task<AgentWritePlan?> PrepareUpdateItemAsync(BudgetChatItemEditRequest request, CancellationToken ct)
    {
        if (request.ItemId <= 0 || (request.Name is not null && !ValidName(request.Name)) ||
            (request.Amount is { } amount && !ValidAmount(amount)))
        {
            return null;
        }

        var editable = await FindEditableItemAsync(request.ItemId, ct);
        if (editable is not { } state)
        {
            return null;
        }

        var item = state.Item;
        var update = CreateItemUpdate(request, item, state.Budget);
        if (update.FromDate > update.ToDate || update.Rules.Count > 4 || update.Rules.Any(rule => rule is null) ||
            update.ComponentBudgetItemIds.Count + update.ExcludedComponentBudgetItemIds.Count > 8)
        {
            return null;
        }

        var explicitComponents = request.ComponentBudgetItemIds is not null || request.ExcludedComponentBudgetItemIds is not null;
        var candidates = explicitComponents ? await _snapshots.ReadBudgetItemsForApprovalAsync(state.Budget.Month, ct) : [];
        var ids = update.ComponentBudgetItemIds.Concat(update.ExcludedComponentBudgetItemIds).Distinct().ToArray();
        var components = candidates.Where(child => child.BudgetId == state.Budget.Id && ids.Contains(child.Id) && child.Id != item.Id)
            .OrderBy(child => child.Id).ToArray();
        if (explicitComponents && components.Length != ids.Length)
        {
            return null;
        }

        if (Stamp(update) == Stamp(CreateItemUpdate(new BudgetChatItemEditRequest(item.Id), item, state.Budget)))
        {
            return null;
        }

        var details = new List<string>
        {
            $"Name: {item.Name} → {update.Name}",
            $"Amount: {Rand(item.Amount)} → {Rand(update.Amount)}",
            $"Recurring: {item.IsRecurring} → {update.IsRecurring}; minimum target: {item.IsMinimumAmount} → {update.IsMinimumAmount}",
            request.ReplaceMatchingDates ? $"New matching dates: {FormatDate(update.FromDate)} to {FormatDate(update.ToDate)}" : "Matching dates unchanged.",
            request.ReplaceCategory ? $"New category ID: {update.TransactionCategoryId?.ToString(CultureInfo.InvariantCulture) ?? "none"}" : "Category unchanged."
        };
        if (request.Rules is not null)
        {
            details.Add(update.Rules.Count == 0 ? "Replace existing matching rules with no custom rules." : "Replace the matching rules with:");
            details.AddRange(update.Rules.Select(DescribeRule));
        }
        if (explicitComponents)
        {
            details.Add("Included components: " + ListComponents(components, update.ComponentBudgetItemIds));
            details.Add("Excluded components: " + ListComponents(components, update.ExcludedComponentBudgetItemIds));
        }
        if (request.Icon is not null && details.Count < 12)
        {
            details.Add($"Icon: {item.Icon} → {update.Icon}");
        }
        else if (request.Icon is not null)
        {
            return null;
        }

        return new AgentWritePlan($"{item.Name} (#{item.Id}) · {FormatMonth(state.Budget.Month)}", details,
            Stamp(new { Period = PeriodStamp(state.Budget), Item = ItemStamp(item), Components = components.Select(ItemStamp).ToArray() }));
    }

    private async Task<AgentWriteCompletion> UpdateItemAsync(BudgetChatItemEditRequest request, CancellationToken ct)
    {
        var editable = await FindEditableItemAsync(request.ItemId, ct);
        if (editable is not { } state)
        {
            return new(false);
        }

        var update = CreateItemUpdate(request, state.Item, state.Budget);
        var result = await _service.UpdateBudgetItemAsync(state.Item.Id, update, ct);
        return result.Id == state.Item.Id ? BudgetItemCompletion(result) : new(false);
    }

    private static UpdateBudgetItemRequest CreateItemUpdate(BudgetChatItemEditRequest request, BudgetItem item, Budget budget)
    {
        return new UpdateBudgetItemRequest(request.Name?.Trim() ?? item.Name, request.Amount ?? item.Amount,
            budget.Id, budget.Month, request.ReplaceMatchingDates ? request.FromDate : item.FromDate,
            request.ReplaceMatchingDates ? request.ToDate : item.ToDate,
            request.IsRecurring ?? item.IsRecurring, request.IsMinimumAmount ?? item.IsMinimumAmount,
            request.ReplaceCategory ? request.TransactionCategoryId : item.TransactionCategoryId,
            request.Rules ?? item.Rules.OrderBy(rule => rule.Id).Select(rule => new CreateBudgetRuleRequest(
                rule.Provider, rule.Category, rule.DescriptionValue, rule.DescriptionMatchType, rule.Name)).ToArray(),
            request.ComponentBudgetItemIds ?? item.Components.Where(component => !component.IsExcluded)
                .Select(component => component.BudgetItemId).Order().ToArray(),
            request.ExcludedComponentBudgetItemIds ?? item.Components.Where(component => component.IsExcluded)
                .Select(component => component.BudgetItemId).Order().ToArray(),
            request.Icon ?? item.Icon);
    }

    private static string DescribeRule(CreateBudgetRuleRequest rule)
    {
        return $"Rule: provider {rule.Provider ?? "any"}, category {rule.Category ?? "any"}, match {rule.DescriptionMatchType?.ToString() ?? "none"}, description {rule.DescriptionValue ?? "any"}, name {rule.Name ?? "any"}";
    }

    private async Task<AgentWritePlan?> PrepareDeleteItemAsync(int id, CancellationToken ct)
    {
        var editable = await FindEditableItemAsync(id, ct);
        if (editable is not { } state || state.Item.IsComponent || state.Item.Components.Count != 0)
        {
            return null;
        }

        return new AgentWritePlan($"{state.Item.Name} (#{id}) · {FormatMonth(state.Budget.Month)}",
            [$"Remove this one ordinary budget item and its {Rand(state.Item.Amount)} allocation.",
             "This does not delete bank transactions, a budget period, or other budget items."],
            Stamp(new { Period = PeriodStamp(state.Budget), Item = ItemStamp(state.Item) }));
    }

    private async Task<AgentWriteCompletion> DeleteItemAsync(int id, CancellationToken ct)
    {
        await _service.DeleteBudgetItemAsync(id, ct);
        return new(true);
    }

    private async Task<Budget?> FindEditablePeriodAsync(int id, CancellationToken ct)
    {
        return (await _snapshots.ReadBudgetsForApprovalAsync(ct)).SingleOrDefault(budget => budget.Id == id && !budget.IsFinalized);
    }

    private async Task<(BudgetItem Item, Budget Budget)?> FindEditableItemAsync(int id, CancellationToken ct)
    {
        if (id <= 0)
        {
            return null;
        }

        var item = (await _snapshots.ReadBudgetItemsForApprovalAsync(null, ct)).SingleOrDefault(value => value.Id == id && !value.IsSystemGenerated);
        if (item?.BudgetId is not int budgetId || item.BudgetMonth is not DateTime month)
        {
            return null;
        }

        var budget = await FindEditablePeriodAsync(budgetId, ct);
        return budget is not null && Month(budget.Month) == Month(month) ? (item, budget) : null;
    }

    private static object PeriodStamp(Budget budget) => new
    {
        budget.Id, budget.Month, budget.FromMonth, budget.ToMonth, budget.Amount, budget.PayDay,
        budget.IsFinalized, budget.PeriodStartDate, budget.PeriodEndDate, budget.AllocatedAmount, budget.BudgetItemCount
    };

    private static object ItemStamp(BudgetItem item) => new
    {
        item.Id, item.Name, item.Icon, item.Amount, item.IsRecurring, item.IsMinimumAmount, item.IsComponent,
        item.ParentBudgetItemId, item.BudgetId, item.BudgetMonth, item.FromDate, item.ToDate, item.TransactionCategoryId,
        Rules = item.Rules.OrderBy(rule => rule.Id).ToArray(),
        Components = item.Components.OrderBy(component => component.BudgetItemId)
            .Select(component => new { component.BudgetItemId, component.Name, component.Amount, component.IsExcluded }).ToArray()
    };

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

    private static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 100;
    private static bool ValidAmount(decimal amount) => amount > 0 && amount <= 999_999_999m && decimal.Round(amount, 2) == amount;
    private static DateTime Month(DateTime value) => new(value.Year, value.Month, 1, 0, 0, 0, DateTimeKind.Utc);
    private static string FormatMonth(DateTime value) => value.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
    private static string FormatDate(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "period default";
    private static string Rand(decimal value) => "R" + value.ToString("N2", CultureInfo.InvariantCulture);
    private static string Stamp(object value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, InputOptions)));
    private static string ListComponents(IEnumerable<BudgetItem> items, IReadOnlyList<int> ids) => ids.Count == 0
        ? "none" : string.Join(", ", items.Where(item => ids.Contains(item.Id)).Select(item => $"{item.Name} (#{item.Id})"));

    [Description("Propose creating one budget period for an eligible month. Ask for the month, amount and payday if unclear. The server obtains manual confirmation.")]
    private static string CreatePeriodSchema(BudgetChatPeriodRequest request) => throw DirectInvocation();

    [Description("Propose changing a budget total or payday for an exact owned budget ID. The month cannot be moved or finalized.")]
    private static string UpdatePeriodSchema(BudgetChatPeriodEditRequest request) => throw DirectInvocation();

    [Description("Propose adding an ordinary item to an existing budget. Use the exact budget and month. Include only matching rules and components the user requested; ask if uncertain.")]
    private static string CreateItemSchema(CreateBudgetItemRequest request) => throw DirectInvocation();

    [Description("Propose explicitly requested changes to one exact ordinary budget item. Omitted fields preserve existing values; never infer replacement dates, rules, category or components.")]
    private static string UpdateItemSchema(BudgetChatItemEditRequest request) => throw DirectInvocation();

    [Description("Propose deleting one ordinary budget item by its exact owned ID. A customer must manually review and approve the removal.")]
    private static string DeleteItemSchema(int itemId) => throw DirectInvocation();

    private static InvalidOperationException DirectInvocation() =>
        new("Budget writes must use the server-controlled approval contract.");
}
