using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes transaction categories, category rules, and category-assigned transactions.</summary>
public sealed class CategorizationToolProvider : IAgentToolProvider
{
    private readonly ITransactionCategorizationService _categorizationService;
    private readonly ICustomTransactionCategoryService _customCategoryService;

    /// <summary>Initializes a new instance of the <see cref="CategorizationToolProvider"/> class.</summary>
    /// <param name="categorizationService">The transaction categorization service.</param>
    /// <param name="customCategoryService">The custom category service.</param>
    public CategorizationToolProvider(
        ITransactionCategorizationService categorizationService,
        ICustomTransactionCategoryService customCategoryService)
    {
        _categorizationService = categorizationService;
        _customCategoryService = customCategoryService;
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
            new AgentTool(TransactionsCapability.Categories, TransactionsCapability.Operations.CategoriesTransactions, AgentPermissionKind.Read, AIFunctionFactory.Create(QueryCategoryTransactionsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read))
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
}
