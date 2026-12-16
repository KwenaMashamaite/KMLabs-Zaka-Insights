using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>The trusted validation and commit implementation a genuine write descriptor must provide.</summary>
/// <param name="MutationKind">The specific business mutation for approval risk classification.</param>
/// <param name="PrepareAsync">Validates the exact arguments, resolves owned state and computes a safe preview; never mutates data.</param>
/// <param name="CommitAsync">Uses the same validated arguments and state token and atomically rechecks business preconditions before reporting success.</param>
/// <param name="CommitWithRecordAsync">The same trusted commit with an exact record result where the provider supports it.</param>
/// <param name="AllowsAutoApproval">Whether the operation is explicitly classified as eligible for auto approval.</param>
public sealed record AgentWriteContract(
    AgentMutationKind MutationKind,
    Func<AIFunctionArguments, CancellationToken, Task<AgentWritePlan?>> PrepareAsync,
    Func<AIFunctionArguments, string, CancellationToken, Task<bool>> CommitAsync,
    bool AllowsAutoApproval = false,
    Func<AIFunctionArguments, string, CancellationToken, Task<AgentWriteCompletion>>? CommitWithRecordAsync = null);
