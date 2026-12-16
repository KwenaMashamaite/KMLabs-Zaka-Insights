using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Agents.Tools;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Approvals;

/// <summary>The internal, short-lived candidate bound to an authenticated user and one conversation turn.</summary>
/// <param name="Owner">The authenticated owner.</param>
/// <param name="TurnId">The server-owned generation identifier.</param>
/// <param name="Approval">The visible proposal.</param>
/// <param name="CapabilityKey">The registered provider capability.</param>
/// <param name="SubAreaKey">The operation sub-area.</param>
/// <param name="OperationKey">The exact registered write key.</param>
/// <param name="Kind">The exact mutation kind at proposal time.</param>
/// <param name="Arguments">A detached copy of the original arguments, never sent as trusted instructions.</param>
/// <param name="Plan">The registered provider’s preview and state discriminator.</param>
internal sealed record AgentWriteProposal(string Owner, Guid TurnId, AgentWriteApproval Approval,
    string CapabilityKey, string SubAreaKey, string OperationKey, AgentMutationKind Kind, JsonElement Arguments, AgentWritePlan Plan);
