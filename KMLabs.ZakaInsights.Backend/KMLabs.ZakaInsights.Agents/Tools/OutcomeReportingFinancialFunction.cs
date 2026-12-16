using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Decorates an interactive read tool with the financial outcome contract.</summary>
internal sealed class OutcomeReportingFinancialFunction : AIFunction
{
    private readonly AIFunction _inner;
    private readonly FinancialToolOutcomeAdapter _outcomes;

    /// <summary>Wraps a read without altering its arguments or authorization.</summary>
    /// <param name="inner">The underlying financial read function.</param>
    /// <param name="outcomes">The scoped result classifier.</param>
    public OutcomeReportingFinancialFunction(AIFunction inner, FinancialToolOutcomeAdapter outcomes)
    {
        _inner = inner;
        _outcomes = outcomes;
    }

    /// <inheritdoc />
    public override string Name => _inner.Name;

    /// <inheritdoc />
    public override string Description => _inner.Description;

    /// <inheritdoc />
    public override JsonElement JsonSchema => _inner.JsonSchema;

    /// <inheritdoc />
    public override IReadOnlyDictionary<string, object?> AdditionalProperties => _inner.AdditionalProperties;

    /// <inheritdoc />
    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        return await _outcomes.ReadAsync(_inner, arguments, cancellationToken);
    }
}
