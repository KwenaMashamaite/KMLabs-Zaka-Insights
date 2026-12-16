using System.Text.Json;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Rechecks a granted function immediately before invoking its implementation.</summary>
internal sealed class AuthorizedAgentFunction : AIFunction
{
    private readonly AIFunction _inner;
    private readonly Func<AIFunctionArguments, CancellationToken, Task<bool>> _isAllowed;

    /// <summary>Wraps a model function without changing any of its exposed metadata.</summary>
    /// <param name="inner">The function composed from an authorized descriptor.</param>
    /// <param name="isAllowed">The fresh owner-bound policy check.</param>
    public AuthorizedAgentFunction(AIFunction inner, Func<CancellationToken, Task<bool>> isAllowed)
    {
        _inner = inner;
        _isAllowed = (_, ct) => isAllowed(ct);
    }

    /// <summary>Wraps a tool whose permission and approval must be checked for these exact arguments.</summary>
    /// <param name="inner">The model-facing function.</param>
    /// <param name="isAllowed">The owner-bound authorization plus argument-specific approval check.</param>
    public AuthorizedAgentFunction(AIFunction inner, Func<AIFunctionArguments, CancellationToken, Task<bool>> isAllowed)
    {
        _inner = inner;
        _isAllowed = isAllowed;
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
    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        if (!await _isAllowed(arguments, cancellationToken))
        {
            throw new UnauthorizedAccessException("This Financial Chat action is not available under the current tool permissions.");
        }

        return await _inner.InvokeAsync(arguments, cancellationToken);
    }
}
