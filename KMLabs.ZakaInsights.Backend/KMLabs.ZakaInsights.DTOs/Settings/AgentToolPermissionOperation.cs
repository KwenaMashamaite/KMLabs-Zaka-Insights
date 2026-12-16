namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>A supported tool operation with stable hierarchy keys, labels and effective access.</summary>
/// <param name="Key">The operation key.</param>
/// <param name="Capability">The parent capability key.</param>
/// <param name="CapabilityLabel">The parent capability display name.</param>
/// <param name="SubArea">The parent sub-area key.</param>
/// <param name="SubAreaLabel">The parent sub-area display name.</param>
/// <param name="Label">The operation's user-facing explanation.</param>
/// <param name="Allowed">Whether current policy and saved selections grant this operation.</param>
/// <param name="Kind">The exact operation kind: read, create, update or delete.</param>
public sealed record AgentToolPermissionOperation(
    string Key, string Capability, string CapabilityLabel, string SubArea, string SubAreaLabel, string Label, bool Allowed, string Kind = "read");
