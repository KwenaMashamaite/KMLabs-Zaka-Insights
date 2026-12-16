using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json;
using System.Transactions;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes transaction categories, category rules, and category-assigned transactions.</summary>
public sealed class CategorizationToolProvider : IAgentToolProvider
{
    private readonly ITransactionCategorizationService _categorizationService;
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web);

    private readonly ICustomTransactionCategoryService _customCategoryService;
    private readonly IFinancialDataService _financialData;
    private readonly ICurrentUserContext _currentUser;
    private readonly CategorizationDbContext _database;

    /// <summary>Initializes a new instance of the <see cref="CategorizationToolProvider"/> class.</summary>
    /// <param name="categorizationService">The transaction categorization service.</param>
    /// <param name="customCategoryService">The custom category service.</param>
    /// <param name="financialData">The service that applies custom category changes across providers.</param>
    /// <param name="currentUser">The signed-in user context.</param>
    /// <param name="database">The source for owned category assignment rule snapshots.</param>
    public CategorizationToolProvider(
        ITransactionCategorizationService categorizationService,
        ICustomTransactionCategoryService customCategoryService,
        IFinancialDataService financialData,
        ICurrentUserContext currentUser,
        CategorizationDbContext database)
    {
        _categorizationService = categorizationService;
        _customCategoryService = customCategoryService;
        _financialData = financialData;
        _currentUser = currentUser;
        _database = database;
    }

    /// <inheritdoc />
    public string CapabilityKey => TransactionsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetCategoriesAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesRules, AgentPermissionKind.Read)),
            new AgentTool(TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesCustom, AgentPermissionKind.Read, AIFunctionFactory.Create(GetCustomCategoriesAsync)),
            new AgentTool(TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesRules, AgentPermissionKind.Read, AIFunctionFactory.Create(GetEffectiveRulesAsync)),
            new AgentTool(TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesTransactions, AgentPermissionKind.Read, AIFunctionFactory.Create(QueryCategoryTransactionsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read)),
            Write<SaveCustomTransactionCategoryRequest>(TransactionsCapability.Operations.CreateCustomCategory,
                AgentMutationKind.Create, AIFunctionFactory.Create(CreateCustomCategorySchema), PrepareCreateAsync, CreateAsync),
            Write<ChatCustomCategoryEditRequest>(TransactionsCapability.Operations.UpdateCustomCategory,
                AgentMutationKind.Update, AIFunctionFactory.Create(UpdateCustomCategorySchema),
                (request, ct) => PrepareExistingAsync(request.CategoryId, request.Name, false, ct), UpdateAsync),
            Write<int>(TransactionsCapability.Operations.DeleteCustomCategory,
                AgentMutationKind.Delete, AIFunctionFactory.Create(DeleteCustomCategorySchema),
                (id, ct) => PrepareExistingAsync(id, null, true, ct), DeleteAsync, "categoryId")
        ];
    }

    [Description("Gets the user's complete transaction-category hierarchy with financial rules and category metadata.")]
    private async Task<string> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _categorizationService.GetCategoriesAsync(cancellationToken));
    }

    [Description("Gets the user's custom transaction categories ordered by name.")]
    private async Task<string> GetCustomCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _customCategoryService.GetCategoriesAsync(cancellationToken));
    }

    [Description("Gets all effective assignment rules for a category, including rules inherited from child categories.")]
    private async Task<string> GetEffectiveRulesAsync(
        [Description("The transaction category identifier.")] int categoryId,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _categorizationService.GetEffectiveRulesAsync(categoryId, cancellationToken));
    }

    [Description("Gets transactions and summaries assigned to one category, optionally bounded by transaction dates.")]
    private async Task<string> QueryCategoryTransactionsAsync(
        [Description("The transaction category identifier.")] int categoryId,
        [Description("Optional inclusive first transaction date.")] DateTime? fromDate = null,
        [Description("Optional inclusive final transaction date.")] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var filter = new ZInTransactionFilter
        {
            FromDate = fromDate,
            ToDate = toDate
        };

        var result = await _categorizationService.QueryTransactionsAsync(
            categoryId,
            filter,
            cancellationToken);
        return JsonSerializer.Serialize(result);
    }

    private static AgentTool Write<T>(string operation, AgentMutationKind kind, AIFunction schema,
        Func<T, CancellationToken, Task<AgentWritePlan?>> prepare, Func<T, CancellationToken, Task<bool>> change,
        string argumentKey = "request")
    {
        return new AgentTool(TransactionsCapability.Categories, operation, AgentPermissionKind.Write, schema)
        {
            WriteContract = new AgentWriteContract(kind,
                async (arguments, ct) => TryRead<T>(arguments, argumentKey, out var selected)
                    ? await prepare(selected!, ct) : null,
                async (arguments, stateToken, ct) =>
                {
                    if (!TryRead<T>(arguments, argumentKey, out var selected))
                    {
                        return false;
                    }

                    using var scope = new TransactionScope(TransactionScopeOption.Required,
                        new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
                        TransactionScopeAsyncFlowOption.Enabled);
                    var current = await prepare(selected!, ct);
                    if (current is null || current.StateToken != stateToken || !await change(selected!, ct))
                    {
                        return false;
                    }

                    scope.Complete();
                    return true;
                })
        };
    }

    private async Task<AgentWritePlan?> PrepareCreateAsync(SaveCustomTransactionCategoryRequest request, CancellationToken ct)
    {
        var name = CleanName(request.Name);
        if (string.IsNullOrWhiteSpace(_currentUser.UserId) || name is null ||
            await _customCategoryService.FindCategoryAsync(name, ct) is not null)
        {
            return null;
        }

        return new AgentWritePlan(name,
            [$"Create one shared custom transaction category: {name}.", "No existing transaction assignments are changed."],
            Stamp(new { _currentUser.UserId, Name = name }));
    }

    private async Task<AgentWritePlan?> PrepareExistingAsync(int categoryId, string? requestedName, bool delete, CancellationToken ct)
    {
        var newName = CleanName(requestedName);
        if (categoryId <= 0 || string.IsNullOrWhiteSpace(_currentUser.UserId) || (!delete && newName is null))
        {
            return null;
        }

        var category = (await _customCategoryService.GetCategoriesAsync(ct)).SingleOrDefault(item => item.Id == categoryId);
        if (category is null || (!delete && string.Equals(newName, category.Name, StringComparison.Ordinal)))
        {
            return null;
        }

        if (newName is not null && await _customCategoryService.FindCategoryAsync(newName, ct) is { } duplicate &&
            duplicate.Id != categoryId)
        {
            return null;
        }

        var ruleIds = await _database.TransactionCategoryRules.AsNoTracking()
            .Where(rule => rule.UserId == _currentUser.UserId && rule.Category == category.Name)
            .OrderBy(rule => rule.Id)
            .Select(rule => rule.Id)
            .ToArrayAsync(ct);
        var changes = delete
            ? new[] { $"Delete custom category: {category.Name} (#{category.Id}).",
                $"Remove {ruleIds.Length} shared assignment rule(s) for this category.",
                "Existing matching bank-specific overrides and rules are cleared; affected transactions can fall back to their original category. No transactions are deleted.",
                "The app blocks deletion while this category is used by a split." }
            : new[] { $"Rename {category.Name} (#{category.Id}) to {newName}.",
                $"Update {ruleIds.Length} shared assignment rule(s) to use the new name.",
                "Matching provider categories, category overrides and rules use the new name. No transactions are deleted." };
        return new AgentWritePlan($"{category.Name} (#{category.Id})", changes,
            Stamp(new { _currentUser.UserId, Category = category, NewName = newName, Delete = delete, RuleIds = ruleIds }));
    }

    private async Task<bool> CreateAsync(SaveCustomTransactionCategoryRequest request, CancellationToken ct)
    {
        return (await _financialData.CreateCustomTransactionCategoryAsync(new(request.Name.Trim()), ct)).Id > 0;
    }

    private async Task<bool> UpdateAsync(ChatCustomCategoryEditRequest request, CancellationToken ct)
    {
        return (await _financialData.UpdateCustomTransactionCategoryAsync(request.CategoryId, new(request.Name.Trim()), ct)).Id == request.CategoryId;
    }

    private async Task<bool> DeleteAsync(int categoryId, CancellationToken ct)
    {
        await _financialData.DeleteCustomTransactionCategoryAsync(categoryId, ct);
        return true;
    }

    private static string? CleanName(string? name)
    {
        var value = name?.Trim();
        return value is { Length: > 0 and <= 150 } ? value : null;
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

    private static string Stamp(object value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, InputOptions)));

    [Description("Propose creating a shared custom transaction category with a unique name. The same category is available to all supported bank providers. Requires manual approval.")]
    private static string CreateCustomCategorySchema(SaveCustomTransactionCategoryRequest request) => throw DirectInvocation();

    [Description("Propose renaming one owned custom transaction category by exact shared custom category ID and new name. Existing matching assignments follow the new name. Requires manual approval.")]
    private static string UpdateCustomCategorySchema(ChatCustomCategoryEditRequest request) => throw DirectInvocation();

    [Description("Propose deleting one owned custom transaction category by exact shared custom category ID. Existing matching assignment rules and overrides are cleared. Does not delete imported transactions. Requires manual approval.")]
    private static string DeleteCustomCategorySchema(int categoryId) => throw DirectInvocation();

    private static InvalidOperationException DirectInvocation() =>
        new("Custom category writes must use the Financial Chat approval flow.");
}
