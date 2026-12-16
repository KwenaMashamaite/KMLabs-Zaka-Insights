namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>The full permission settings for one account: every capability with its current grants.</summary>
    public sealed class AgentPermissionSettings
    {
        /// <summary>Gets or sets the per-capability permission state in display order.</summary>
        public IReadOnlyList<AgentCapabilityPermission> Capabilities { get; set; } = [];

    }
}
