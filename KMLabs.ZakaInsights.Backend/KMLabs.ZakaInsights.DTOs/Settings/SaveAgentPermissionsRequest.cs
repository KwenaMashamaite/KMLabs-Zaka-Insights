namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>A request to replace an account's agent permissions across every supplied sub-area.</summary>
    public sealed class SaveAgentPermissionsRequest
    {
        /// <summary>Gets or sets the per-capability grants to persist.</summary>
        public IReadOnlyList<SaveAgentCapabilityPermission> Capabilities { get; set; } = [];
    }
}
