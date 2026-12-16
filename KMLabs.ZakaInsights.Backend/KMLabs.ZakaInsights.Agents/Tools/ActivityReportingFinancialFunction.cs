using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>
/// Observes actual invocation of a financial data tool without copying its inputs or output.
/// </summary>
internal sealed class ActivityReportingFinancialFunction : AIFunction
{
    private readonly AIFunction _inner;
    private readonly FinancialChatActivity _activity;
    private readonly FinancialChatActivityStage _stage;

    /// <summary>
    /// Wraps an existing function without altering its metadata or result.
    /// </summary>
    /// <param name="inner">The original financial-data function.</param>
    /// <param name="activity">The request-scoped observer.</param>
    public ActivityReportingFinancialFunction(AIFunction inner, FinancialChatActivity activity)
    {
        _inner = inner;
        _activity = activity;
        _stage = ResolveStage(inner.Name);
    }

    /// <inheritdoc />
    public override string Name => _inner.Name;

    /// <inheritdoc />
    public override string Description => _inner.Description;

    /// <inheritdoc />
    public override JsonElement JsonSchema => _inner.JsonSchema;

    /// <inheritdoc />
    public override JsonElement? ReturnJsonSchema => _inner.ReturnJsonSchema;

    /// <inheritdoc />
    public override IReadOnlyDictionary<string, object?> AdditionalProperties => _inner.AdditionalProperties;

    /// <inheritdoc />
    protected override async ValueTask<object?> InvokeCoreAsync(
        AIFunctionArguments arguments,
        CancellationToken cancellationToken)
    {
        await _activity.ReportAsync(_stage, cancellationToken);
        return await _inner.InvokeAsync(arguments, cancellationToken);
    }

    private static FinancialChatActivityStage ResolveStage(string functionName)
    {
        if (functionName.StartsWith("GetBudget", StringComparison.Ordinal))
        {
            return FinancialChatActivityStage.CheckingBudgets;
        }

        if (functionName.StartsWith("GetSavings", StringComparison.Ordinal))
        {
            return FinancialChatActivityStage.CheckingSavings;
        }

        if (functionName.Contains("Transaction", StringComparison.Ordinal))
        {
            return FinancialChatActivityStage.CheckingTransactions;
        }

        return FinancialChatActivityStage.CheckingFinancialData;
    }
}
